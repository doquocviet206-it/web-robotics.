#:project ..
#:package Microsoft.EntityFrameworkCore.InMemory@10.0.15
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run -c Release --file tests/ChatRecoveryChecks.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

var options = new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
    .UseInMemoryDatabase("chat-recovery-" + Guid.NewGuid()).Options;
var config = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath("appsettings.json")).Build();
config["Chatbot:Gemini:ApiKey"] = "offline-test";
var blocked = new NoNetwork();
using var http = new HttpClient(blocked);
var services = new ServiceCollection()
    .AddLogging()
    .AddSingleton<IConfiguration>(config)
    .AddSingleton(new GeminiChatClient(http, config))
    .AddScoped<RoboticsDbContext>(_ => new MySqlRoboticsDbContext(options))
    .AddScoped<RoboticsDataService>()
    .AddScoped<RoboticsChatKnowledge>()
    .AddScoped<RoboticsAssistantService>();
// A provider without the shared repairs gives us the original route for the
// same published rows, independent of how quickly the background scan finishes.
using var baseline = services.BuildServiceProvider();
using var app = services.AddSingleton<ChatCatalogRepairs>().BuildServiceProvider();
using var writer = new MySqlRoboticsDbContext(options);
var log = new ScanLog();
using var worker = new ChatCatalogMonitor(app.GetRequiredService<IServiceScopeFactory>(), log);
worker.Observe(writer);
var assertions = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    assertions++;
}

async Task<ChatbotResponse> Ask(string question, bool beforeRepair = false)
{
    // Each request has a fresh DbContext, catalog snapshot and language state.
    using var scope = (beforeRepair ? baseline : app).CreateScope();
    var assistant = scope.ServiceProvider.GetRequiredService<RoboticsAssistantService>();
    var answer = await assistant.ReplyAsync(question, [], null, default);
    Check(!JsonSerializer.Serialize(answer).Contains("NONPUBLIC"), "Private data returned for " + question);
    return answer;
}

bool Answers(ChatbotResponse answer, string title, string expectedText, string url) =>
    answer.Mode is "local" or "browse" && answer.Reply.Contains(title) && answer.Reply.Contains(expectedText) &&
    answer.RelatedLinks.SequenceEqual([url]) && answer.Sources.Select(s => s.Url).SequenceEqual([url]);

async Task Expect(string question, string title, string expectedText, string url)
{
    var answer = await Ask(question);
    Check(Answers(answer, title, expectedText, url),
        $"{question} => expected {title} at {url}, got {answer.Mode} {string.Join(", ", answer.RelatedLinks)} {answer.Reply}");
}

async Task ExpectGone(string question, string url, string previousText)
{
    var answer = await Ask(question);
    Check(!answer.RelatedLinks.Contains(url) && answer.Sources.All(s => s.Url != url)
        && !JsonSerializer.Serialize(answer).Contains(previousText), "Stale recovery for " + question);
}

const string project = "Robot bóng đá RoboCup", slug = "robocup", projectUrl = "/Projects/Detail/" + slug;
const string renamed = "Dự án Robot bóng đá Olympia";
var cpp = new LabDocGuide { Title = "C++", Description = "Firmware AX-12" };
var csharp = new LabDocGuide { Title = "C#", Description = "Control panel FX-53" };
var heartbeat = new KnowledgeArticle { Title = "Hiệu chuẩn lidar", Slug = "calibration", Summary = "Revision 1" };
await worker.StartAsync(default);
try
{
    await log.Expect(0);
    writer.Projects.Add(new ProjectItem { Title = project, Slug = slug, ShortDescription = "Telemetry A42" });
    writer.Documents.AddRange(cpp, csharp);
    writer.Articles.Add(heartbeat);
    writer.Projects.Add(new ProjectItem { Title = project, Slug = "NONPUBLIC-scheduled", ShortDescription = "NONPUBLIC" })
        .Property(p => p.PublishUtc).CurrentValue = DateTime.UtcNow.AddDays(2);
    await writer.SaveChangesAsync();

    var targets = new[] {
        ("dự án", "project", project, "Telemetry A42", projectUrl),
        ("tài liệu", "document", cpp.Title, cpp.Description, $"/Docs#doc-{cpp.Id}"),
        ("tài liệu", "document", csharp.Title, csharp.Description, $"/Docs#doc-{csharp.Id}")
    };
    var misses = 0;
    foreach (var (vi, en, title, text, url) in targets)
        foreach (var q in new[] { $"Chi tiết {vi} {title}", $"Details of {en} {title}" })
            if (!Answers(await Ask(q, beforeRepair: true), title, text, url)) misses++;
    Check(misses > 0, "Fixtures did not exercise a broken lookup.");

    // The monitored provider has received no questions yet.
    await log.Expect(4, requireRepair: true);
    foreach (var (vi, en, title, text, url) in targets)
        foreach (var q in new[] { $"Chi tiết {vi} {title}", $"Details of {en} {title}", title })
            await Expect(q, title, text, url);
    await Expect("chi tiet du an robot bong da robocup?", project, "Telemetry A42", projectUrl);
    await Expect("Tell me about the project " + project, project, "Telemetry A42", projectUrl);
    await Expect("Cho tôi biết thêm chi tiết về dự án " + project, project, "Telemetry A42", projectUrl);
    await Expect("Tell me more about the project " + project, project, "Telemetry A42", projectUrl);
    foreach (var q in new[] { "Kết quả bóng đá hôm nay?", "What is the football score?" })
    {
        var unrelated = await Ask(q);
        Check(unrelated.Mode == "out_of_scope" && unrelated.Sources.Count == 0, "Overbroad mapping for " + q);
    }

    // Unrelated saves must not drop a previous successful repair.
    heartbeat.Summary = "Revision 2";
    writer.SaveChanges();
    await log.Expect(4);
    await Expect("Chi tiết dự án " + project, project, "Telemetry A42", projectUrl);
    await Expect("Details of document C++", cpp.Title, cpp.Description, $"/Docs#doc-{cpp.Id}");

    // This context is deliberately NOT observed. Cached repairs must read live
    // public rows and reject obsolete names even before another scan runs.
    using var external = new MySqlRoboticsDbContext(options);
    var row = await external.Projects.SingleAsync(p => p.Slug == slug);
    row.ShortDescription = "Telemetry B73";
    await external.SaveChangesAsync();
    await Expect("Details of project " + project, project, "Telemetry B73", projectUrl);
    row.Title = renamed;
    await external.SaveChangesAsync();
    await ExpectGone("Chi tiết dự án " + project, projectUrl, "Telemetry B73");
    // There has been no event for this new title. The first visitor still gets a checked answer.
    await Expect("Chi tiết dự án " + renamed, renamed, "Telemetry B73", projectUrl);
    await Expect(renamed, renamed, "Telemetry B73", projectUrl);
    heartbeat.Summary = "Revision 3";
    await writer.SaveChangesAsync();
    await log.Expect(4);
    await Expect("Chi tiết dự án " + renamed, renamed, "Telemetry B73", projectUrl);
    await Expect(renamed, renamed, "Telemetry B73", projectUrl);

    external.Entry(row).Property(p => p.IsHidden).CurrentValue = true;
    row.ShortDescription = "NONPUBLIC hidden";
    external.Documents.Remove(await external.Documents.SingleAsync(d => d.Id == cpp.Id));
    await external.SaveChangesAsync();
    await ExpectGone("Details of project " + renamed, projectUrl, "Telemetry B73");
    await ExpectGone("Chi tiết tài liệu C++", $"/Docs#doc-{cpp.Id}", cpp.Description);
    await Expect("Details of document C#", csharp.Title, csharp.Description, $"/Docs#doc-{csharp.Id}");

    heartbeat.Summary = "Revision 4";
    await writer.SaveChangesAsync();
    await log.Expect(2);
    await ExpectGone(renamed, projectUrl, "Telemetry B73");
    await ExpectGone("Details of document C++", $"/Docs#doc-{cpp.Id}", cpp.Description);
    await ExpectGone("Details of document C++", $"/Docs#doc-{csharp.Id}", csharp.Description);
    await ExpectGone("C++", $"/Docs#doc-{csharp.Id}", csharp.Description);

    // These published titles contain words that the general sports filter rejects.
    var article = new KnowledgeArticle { Title = "Robot bóng đá Q17", Slug = "q17", Summary = "Tracking Q17",
        ReviewStatus = ArticleReviewStatus.Published };
    var paper = new ResearchPublication { Title = "Soccer robotics X8", Abstract = "Model X8", Year = 2026 };
    var issue = new MagazineIssue { Name = "Robot football M12", Number = 12, Topic = "Spring edition",
        ReleaseDate = new(2025, 3, 1), IsPublished = true };
    writer.Articles.Add(article);
    writer.Publications.Add(paper);
    writer.MagazineIssues.Add(issue);
    await writer.SaveChangesAsync();
    await log.Expect(5, requireRepair: true);
    const string articleUrl = "/Knowledge/Detail/q17";
    foreach (var (vi, en, title, text, url) in new[] {
        ("bài viết", "article", article.Title, article.Summary, articleUrl),
        ("công bố", "publication", paper.Title, paper.Abstract, $"/Research#paper-{paper.Id}"),
        ("tạp chí", "magazine", issue.Name, issue.Topic, $"/tap-chi/{issue.Id}")
    })
    {
        await Expect($"Chi tiết {vi} {title}", title, text, url);
        await Expect($"Details of {en} {title}", title, text, url);
        await Expect(title, title, text, url);
    }
    await Expect("Giải thích thêm về nội dung: " + article.Title, article.Title, article.Summary, articleUrl);
    await Expect("Explain the article " + article.Title, article.Title, article.Summary, articleUrl);
    article.ReviewStatus = ArticleReviewStatus.Pending;
    issue.IsPublished = false;
    writer.Publications.Remove(paper);

    // An ambiguous repair must not be accepted or point at an arbitrary source.
    const string duplicate = "Hệ thống RoboCup Soccer";
    writer.Projects.AddRange(new ProjectItem { Title = duplicate, Slug = "dup-a", ShortDescription = "First robot" },
        new ProjectItem { Title = duplicate, Slug = "dup-b", ShortDescription = "Second robot" });
    await writer.SaveChangesAsync();
    await log.ExpectAmbiguity();
    await ExpectGone(article.Title, articleUrl, article.Summary);
    await ExpectGone(paper.Title, $"/Research#paper-{paper.Id}", paper.Abstract);
    await ExpectGone(issue.Name, $"/tap-chi/{issue.Id}", issue.Topic);
    var ambiguous = await Ask("Chi tiết dự án " + duplicate);
    Check(ambiguous.Mode == "browse" && ambiguous.Sources.Count == 2 &&
        ambiguous.RelatedLinks.Contains("/Projects/Detail/dup-a") && ambiguous.RelatedLinks.Contains("/Projects/Detail/dup-b"),
        "Ambiguous recovery should present the public alternatives.");
    await Expect("Details of document C#", csharp.Title, csharp.Description, $"/Docs#doc-{csharp.Id}");
    var firmware = new LabDocGuide { Title = "C# firmware", Description = "C sharp release" };
    external.Documents.Add(firmware);
    await external.SaveChangesAsync();
    await ExpectGone("C++ firmware", $"/Docs#doc-{firmware.Id}", firmware.Description);
    await ExpectGone("Document C++ firmware", $"/Docs#doc-{firmware.Id}", firmware.Description);
    await Expect("C# firmware", firmware.Title, firmware.Description, $"/Docs#doc-{firmware.Id}");
    Check(blocked.Calls == 0, "Automatic recovery contacted an external model.");
}
finally { await worker.StopAsync(default); }
Console.WriteLine($"{assertions} recovery checks and 7 background scans passed.");

sealed class ScanLog : ILogger<ChatCatalogMonitor>
{
    private readonly Channel<string> _lines = Channel.CreateUnbounded<string>();
    public IDisposable? BeginScope<T>(T state) where T : notnull => null;
    public bool IsEnabled(LogLevel level) => true;
    public void Log<T>(LogLevel level, EventId id, T state, Exception? error, Func<T, Exception?, string> format)
        => _lines.Writer.TryWrite(format(state, error));

    public async Task Expect(int count, bool requireRepair = false)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var line = await _lines.Reader.ReadAsync(timeout.Token);
        if (!line.Contains($"matched all {count} public") ||
            requireRepair && !Regex.IsMatch(line, @"\bverified [1-9]\d* repairs?\b", RegexOptions.IgnoreCase))
            throw new Exception($"Expected {count} matched public entries, got {line}");
    }

    public async Task ExpectAmbiguity()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var line = await _lines.Reader.ReadAsync(timeout.Token);
        if (!line.Contains("2 of 4 entries still unmatched")) throw new Exception(line);
    }
}

sealed class NoNetwork : HttpMessageHandler
{
    public int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Interlocked.Increment(ref Calls);
        throw new InvalidOperationException("Automatic recovery attempted a network request.");
    }
}
