using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace web_robotics.Services;

public sealed class TranslationService(IEnglishTranslator translator, TranslationStore store,
    ILogger<TranslationService> logger, GeminiChatClient? gemini = null) : IDisposable
{
    private readonly MemoryCache _published = new(new MemoryCacheOptions { SizeLimit = 8_000_000 });
    private readonly SemaphoreSlim _inference = new(1, 1);
    private DateTime _retryGeminiUtc;
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.NonBacktracking);
    private static readonly Regex AddedExpansion = new(
        @"\b(?<term>[A-Z][A-Z0-9]{1,10}) +\([A-Z][a-zA-Z-]+(?: +[a-zA-Z-]+)+\)", RegexOptions.NonBacktracking);
    private static readonly Regex Vietnamese = new("[àáảãạăâèéẻẽẹêìíỉĩịòóỏõọôơùúủũụưỳýỷỹỵđ\u1ea0-\u1ef9]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private bool GeminiEnabled => gemini is { IsConfigured: true, TranslationEnabled: true };
    public bool Available => GeminiEnabled || translator.Available;
    public const int MaxLength = 4096;

    // Only specifically marked, public Razor content can authorize an inference.
    // Split before decoding: angle brackets in encoded user text are literal text.
    public static IEnumerable<string> Segments(string html)
    {
        foreach (var fragment in Regex.Split(html, @"<[^>]*>", RegexOptions.NonBacktracking))
        {
            var text = Spaces.Replace(WebUtility.HtmlDecode(fragment), " ").Trim();
            if (text.Length is < 2 or > MaxLength || !Vietnamese.IsMatch(text) ||
                text.Contains('@') || text.Contains("://") || text.Contains("<|") ||
                text.Contains("$$") || text.Contains(@"\(") || text.Contains(@"\[")) continue;
            yield return text;
        }
    }

    public string[] RegisterHtml(string html, TranslationKind kind = TranslationKind.Text)
    {
        var sources = Segments(html).Distinct().ToArray();
        foreach (var text in sources)
        {
            if (kind == TranslationKind.Text && _published.TryGetValue(text, out _)) continue;
            _published.Set(text, kind, new MemoryCacheEntryOptions()
                .SetSize(text.Length + 64).SetSlidingExpiration(TimeSpan.FromHours(4)));
        }
        return sources;
    }

    // The browser loads the static catalog separately. Embed only dynamic results.
    public Task<Dictionary<string, string>> ReadyAsync(string html, CancellationToken token,
        TranslationKind kind = TranslationKind.Text) =>
        store.ReadAsync(RegisterHtml(html, kind).Where(s => !store.Catalog.ContainsKey(s)), token);

    public async Task<string?> GetEnglishAsync(string text, CancellationToken token)
    {
        if (text.Length is < 2 or > MaxLength || !_published.TryGetValue(text, out TranslationKind kind)) return null;
        if (store.Catalog.TryGetValue(text, out var shipped)) return shipped;
        var ready = await store.ReadAsync([text], token);
        if (ready.TryGetValue(text, out var cached)) return cached;
        if (!Available) return null;
        await PrepareAsync([new TranslationSegment(text, kind)], token);
        return (await store.ReadAsync([text], token)).GetValueOrDefault(text);
    }

    internal async Task PrepareAsync(IEnumerable<TranslationSegment> segments, CancellationToken token)
    {
        var group = new List<TranslationSegment>();
        var size = 0;
        foreach (var segment in segments.DistinctBy(x => x.Source))
        {
            if (store.Catalog.ContainsKey(segment.Source)) continue;
            if (group.Count == 20 || size + segment.Source.Length > 6000)
            {
                await PrepareGroupAsync(group, token);
                group.Clear();
                size = 0;
            }
            group.Add(segment);
            size += segment.Source.Length;
        }
        if (group.Count > 0) await PrepareGroupAsync(group, token);
    }

    private async Task PrepareGroupAsync(List<TranslationSegment> group, CancellationToken token)
    {
        await _inference.WaitAsync(token);
        try
        {
            // Recheck misses before paying for inference. A different web process
            // may have persisted them since the HTML was rendered.
            var cached = await store.ReadAsync(group.Select(s => s.Source), token, refreshMisses: true);
            var results = new Dictionary<string, (string English, string Provider)>();
            var pending = new List<TranslationSegment>();
            foreach (var item in group)
            {
                if (cached.ContainsKey(item.Source)) continue;
                if (TechnicalTranslation.Label(item.Source) is { } label) results[item.Source] = (label, "glossary");
                else pending.Add(item);
            }

            if (pending.Count > 0 && GeminiEnabled && DateTime.UtcNow >= _retryGeminiUtc)
            {
                try
                {
                    var output = await gemini!.TranslateAsync(pending, token);
                    for (int i = 0; i < pending.Count; i++)
                    {
                        var source = pending[i].Source;
                        if (Validate(source, output[i]) is { } english)
                            results[source] = (english, gemini.ModelName);
                    }
                }
                catch (Exception ex) when (!token.IsCancellationRequested &&
                    ex is HttpRequestException or IOException or OperationCanceledException or InvalidDataException or JsonException)
                {
                    // Avoid consuming chatbot quota repeatedly when the shared key is rate limited.
                    _retryGeminiUtc = DateTime.UtcNow.AddSeconds(ex is HttpRequestException
                        { StatusCode: HttpStatusCode.TooManyRequests } ? 60 : 15);
                    logger.LogWarning("Gemini translation unavailable ({Reason}, HTTP {Status}).",
                        ex.GetType().Name, (ex as HttpRequestException)?.StatusCode);
                }
            }

            await store.SaveAsync(results, token);
            if (!translator.Available) return;
            foreach (var item in pending.Where(s => !results.ContainsKey(s.Source)))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var output = await TechnicalTranslation.TranslateAsync(translator, item.Source, item.Kind, token);
                    if (Validate(item.Source, output) is { } english)
                        await store.SaveAsync(new() { [item.Source] = (english, "Hunyuan-MT-7B") }, token);
                }
                catch (InvalidDataException) { /* An invalid segment must not stop the remaining article. */ }
            }
        }
        finally { _inference.Release(); }
    }

    private string? Validate(string text, string? english)
    {
        if (string.IsNullOrWhiteSpace(english) || english == text || english.Length > text.Length * 4 + 64 ||
            english.Contains("://") || english.Contains("<|") || english.Contains('@') ||
            Regex.IsMatch(english, @"<[/a-zA-Z][^>]*>|[\u4e00-\u9fff]")) return null;
        // Do not display invented expansions of author-supplied acronyms.
        if (!text.Contains('('))
            english = AddedExpansion.Replace(english, match =>
                text.Contains(match.Groups["term"].Value, StringComparison.Ordinal)
                    ? match.Groups["term"].Value : match.Value);
        if (!TechnicalTranslation.PreservesTechnicalDetails(text, english))
        {
            logger.LogWarning("Translation skipped because a measurement or technical identifier changed.");
            return null;
        }
        return english;
    }

    public void Dispose()
    {
        _published.Dispose();
        _inference.Dispose();
    }
}
