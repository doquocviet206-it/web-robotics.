using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using web_robotics.Data;

namespace web_robotics.Services;

// A fresh context per operation keeps background work separate from the
// editor's transaction and change tracker. Do not store another copy of the source.
public sealed class TranslationStore(DbContextOptions<MySqlRoboticsDbContext> options,
    IHostEnvironment environment, ILogger<TranslationStore> logger) : IDisposable
{
    private readonly MemoryCache _memory = new(new MemoryCacheOptions { SizeLimit = 16_000_000 });
    private readonly string _previousCache = Path.Combine(environment.ContentRootPath, "App_Data", "translations",
        "hunyuan-mt-7b-q4-v3-en");
    internal IReadOnlyDictionary<string, string> Catalog { get; } = LoadCatalog(environment, logger);

    // The browser already loads these public translations. Reuse them when a sample is
    // edited or pinned without sending the original paragraphs to a model again.
    private static Dictionary<string, string> LoadCatalog(IHostEnvironment environment, ILogger logger)
    {
        var root = (environment as IWebHostEnvironment)?.WebRootPath ??
            Path.Combine(environment.ContentRootPath, "wwwroot");
        var path = Path.Combine(root, "i18n", "public.en.json");
        if (!File.Exists(path)) return [];
        try
        {
            using var file = File.OpenRead(path);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(file) ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning("Could not load the public translation catalog ({Reason}).", ex.GetType().Name);
            return [];
        }
    }

    private static string Hash(string source) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));

    private void Remember(string hash, string english) =>
        _memory.Set(hash, english, new MemoryCacheEntryOptions().SetSize(english.Length + 128)
            .SetAbsoluteExpiration(english.Length == 0 ? TimeSpan.FromMinutes(1) : TimeSpan.FromHours(4)));

    internal async Task<Dictionary<string, string>> ReadAsync(IEnumerable<string> sources, CancellationToken token,
        bool refreshMisses = false)
    {
        var ready = new Dictionary<string, string>();
        var missing = new Dictionary<string, string>();
        foreach (var source in sources)
        {
            var hash = Hash(source);
            if (!_memory.TryGetValue(hash, out string? value) || (refreshMisses && string.IsNullOrEmpty(value)))
                missing[hash] = source;
            else if (!string.IsNullOrEmpty(value)) ready[source] = value;
        }
        if (missing.Count == 0) return ready;
        await using var db = new MySqlRoboticsDbContext(options);
        foreach (var keys in missing.Keys.Chunk(128))
        {
            try
            {
                var rows = await db.EnglishTranslations.AsNoTracking()
                    .Where(x => EF.Constant(keys).Contains(x.SourceHash))
                    .ToDictionaryAsync(x => x.SourceHash, x => x.English, StringComparer.OrdinalIgnoreCase, token);
                foreach (var hash in keys)
                {
                    if (!rows.TryGetValue(hash, out var english))
                    {
                        var file = Path.Combine(_previousCache, hash + ".txt");
                        english = File.Exists(file) ? await File.ReadAllTextAsync(file, token) : "";
                    }
                    // A background write may have finished during this query.
                    if (english.Length != 0) Remember(hash, english);
                    else if (_memory.TryGetValue(hash, out string? concurrent)) english = concurrent ?? "";
                    else Remember(hash, "");
                    if (english.Length != 0) ready[missing[hash]] = english;
                }
            }
            catch (Exception ex) when (ex is DbException or IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("Cannot read cached translations ({Reason}).", ex.GetType().Name);
            }
        }
        return ready;
    }

    internal async Task SaveAsync(Dictionary<string, (string English, string Provider)> results, CancellationToken token)
    {
        if (results.Count == 0) return;
        await using var db = new MySqlRoboticsDbContext(options);
        var entries = results.ToDictionary(r => Hash(r.Key), r => r.Value, StringComparer.OrdinalIgnoreCase);
        try
        {
            var pending = entries.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
            while (pending.Count != 0)
            {
                db.EnglishTranslations.AddRange(pending.Select(hash => new EnglishTranslation
                    { SourceHash = hash, English = entries[hash].English, Provider = entries[hash].Provider }));
                try
                {
                    await db.SaveChangesAsync(token);
                    break;
                }
                catch (DbUpdateException)
                {
                    // Another server can finish the same paragraph during inference.
                    // Keep its result and retry only the other rows in the rolled-back batch.
                    db.ChangeTracker.Clear();
                    var keys = pending.ToArray();
                    var existing = await db.EnglishTranslations.AsNoTracking()
                        .Where(x => EF.Constant(keys).Contains(x.SourceHash)).ToListAsync(token);
                    var count = pending.Count;
                    foreach (var row in existing)
                    {
                        if (!pending.Remove(row.SourceHash)) continue;
                        entries[row.SourceHash] = (row.English, row.Provider);
                    }
                    if (pending.Count == count) throw;
                }
            }
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            logger.LogWarning("Could not persist translations ({Reason}). Keeping results in memory.", ex.GetType().Name);
        }
        foreach (var (hash, entry) in entries) Remember(hash, entry.English);
    }

    public void Dispose() => _memory.Dispose();
}
