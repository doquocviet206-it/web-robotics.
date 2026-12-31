#:project ..
#:package Microsoft.EntityFrameworkCore.Sqlite@10.0.12
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/GeminiTranslationChecks.cs. No API key, external HTTP or local model needed.
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

var root = Directory.CreateTempSubdirectory("robolab-gemini-");
try
{
    var environment = Host.CreateEmptyApplicationBuilder(new()).Environment;
    environment.ContentRootPath = root.FullName;
    var options = new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
        .UseSqlite($"Data Source={Path.Combine(root.FullName, "cache.db")};Pooling=False").Options;
    using var db = new MySqlRoboticsDbContext(options);
    await db.Database.EnsureCreatedAsync();
    using var store = new TranslationStore(options, environment, NullLogger<TranslationStore>.Instance);
    var local = new LocalModel();
    var handler = new FakeGemini();
    using var http = new HttpClient(handler);
    TranslationService CreateService(bool enabled = true)
    {
        var config = new ConfigurationManager
        {
            ["Chatbot:Gemini:ApiKey"] = "test-key",
            ["Chatbot:Gemini:Model"] = "gemini-test",
            ["Translation:Gemini:Enabled"] = enabled.ToString()
        };
        return new(local, store, NullLogger<TranslationService>.Instance, new GeminiChatClient(http, config));
    }

    using var service = CreateService();
    using var worker = new TranslationWarmup(service, NullLogger<TranslationWarmup>.Instance);
    const string title = "Thử nghiệm tay gắp", summary = "Đo lực kẹp", body = "Tải trọng 5 kg.";
    worker.Published(new KnowledgeArticle { Title = "Bài chưa duyệt", ReviewStatus = ArticleReviewStatus.Pending });
    worker.Published(new KnowledgeArticle
    {
        Title = title, Summary = summary, ContentMarkdown = body, ReviewStatus = ArticleReviewStatus.Published
    });
    await worker.StartAsync(default);
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
    Dictionary<string, string> ready;
    while ((ready = await service.ReadyAsync($"{title}<br>{summary}<br>{body}", timeout.Token)).Count < 3)
        await Task.Delay(20, timeout.Token);
    await worker.StopAsync(default);
    if (handler.Calls != 1 || !handler.Sources.SequenceEqual([title, summary, body]))
        throw new Exception("Only published segments should reach Gemini in one batch.");
    if (ready[title] != "Gripper test" || ready[summary] != "Measuring grip force" ||
        ready[body] != "Payload 5 kg." || !local.Sources.SequenceEqual([body]))
        throw new Exception("Map by ID and retry only the incorrect measurement locally.");
    var providers = await db.EnglishTranslations.ToDictionaryAsync(x => x.English, x => x.Provider);
    if (providers["Gripper test"] != "gemini-test" || providers["Payload 5 kg."] != "Hunyuan-MT-7B")
        throw new Exception("Incorrect provider recorded for a mixed batch.");

    async Task ExpectLocal(TranslationService translator, string text)
    {
        translator.RegisterHtml(text);
        if (await translator.GetEnglishAsync(text, default) != "Local result" || local.Sources.Last() != text)
            throw new Exception($"No local fallback for {text}");
    }
    handler.Reply = () => new(HttpStatusCode.TooManyRequests);
    await ExpectLocal(service, "Gặp giới hạn");
    await ExpectLocal(service, "Còn trong thời gian chờ");
    if (handler.Calls != 2) throw new Exception("429 should pause subsequent API requests.");

    using var disabled = CreateService(enabled: false);
    await ExpectLocal(disabled, "Tắt dịch qua Gemini");
    if (handler.Calls != 2) throw new Exception("Translation disabled but the chatbot key was used.");

    using var disconnected = CreateService();
    handler.Reply = () => new(HttpStatusCode.OK) { Content = new StreamContent(new DroppedStream()) };
    await ExpectLocal(disconnected, "Mất kết nối khi nhận dữ liệu");
    if (handler.Calls != 3) throw new Exception("The dropped response was not exercised.");
    Console.WriteLine("Gemini publication, ID mapping, selective fallback, 429 backoff, opt-out and disconnect checks passed.");

    // A second web process stores the title while our two-field request is in flight.
    const string shared = "Động cơ mới", extra = "Đo tốc độ";
    handler.Reply = () =>
    {
        using var other = new MySqlRoboticsDbContext(options);
        other.EnglishTranslations.Add(new EnglishTranslation
        {
            SourceHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(shared))),
            English = "New motor", Provider = "other"
        });
        other.SaveChanges();
        return FakeGemini.Success(new { s0 = "New engine", s1 = "Speed measurement" });
    };
    using var racing = CreateService();
    using var concurrent = new TranslationWarmup(racing, NullLogger<TranslationWarmup>.Instance);
    concurrent.Published(new KnowledgeArticle { Title = shared, Summary = extra });
    await concurrent.StartAsync(default);
    var page = $"{shared}<br>{extra}";
    while ((await racing.ReadyAsync(page, timeout.Token)).Count < 2)
        await Task.Delay(20, timeout.Token);
    await concurrent.StopAsync(default);
    using var freshStore = new TranslationStore(options, environment, NullLogger<TranslationStore>.Instance);
    using var fresh = new TranslationService(local, freshStore, NullLogger<TranslationService>.Instance);
    var saved = await fresh.ReadyAsync(page, default);
    if (saved[shared] != "New motor" || saved[extra] != "Speed measurement" || handler.Calls != 4)
        throw new Exception("A concurrent translation lost another field or overwrote an existing translation.");
    Console.WriteLine("Concurrent duplicate did not overwrite or discard other translations.");
}
finally
{
    root.Delete(recursive: true);
}

sealed class FakeGemini : HttpMessageHandler
{
    public int Calls;
    public List<string> Sources { get; } = [];
    // Deliberately shuffled IDs and a changed unit for the last input.
    public Func<HttpResponseMessage> Reply = () =>
        Success(new { s2 = "Payload 5 g.", s0 = "Gripper test", s1 = "Measuring grip force" });

    public static HttpResponseMessage Success(object entries)
    {
        var text = JsonSerializer.Serialize(entries);
        var content = new { parts = new[] { new { text } } };
        return new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { candidates = new[] { new { finishReason = "STOP", content } } })
        };
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        if (request.Headers.GetValues("x-goog-api-key").Single() != "test-key" ||
            !request.RequestUri!.AbsolutePath.EndsWith("/gemini-test:generateContent"))
            throw new Exception("Expected the configured chat key and model.");
        var payload = await request.Content!.ReadFromJsonAsync<JsonElement>(token);
        using var entries = JsonDocument.Parse(payload.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString()!);
        foreach (var entry in entries.RootElement.EnumerateArray()) Sources.Add(entry.GetProperty("text").GetString()!);
        return Reply();
    }
}

sealed class DroppedStream : MemoryStream
{
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => ValueTask.FromException<int>(new IOException("Connection dropped after headers."));
}

sealed class LocalModel : IEnglishTranslator
{
    public bool Available => true;
    public List<string> Sources { get; } = [];
    public Task<string> TranslateAsync(string source, CancellationToken token)
    {
        Sources.Add(source);
        return Task.FromResult(source == "Tải trọng 5 kg." ? "Payload 5 kg." : "Local result");
    }
}
