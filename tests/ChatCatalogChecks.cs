#:project ..
#:package Microsoft.EntityFrameworkCore.InMemory@10.0.15
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run -c Release --file tests/ChatCatalogChecks.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Threading.Channels;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

var options = new DbContextOptionsBuilder<RoboticsDbContext>().UseInMemoryDatabase("live-chat-catalog").Options;
using var editor = new RoboticsDbContext(options);
var config = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath("appsettings.json")).Build();
config["Chatbot:Gemini:ApiKey"] = "offline-test";
using var http = new HttpClient(new NoNetwork());
const string detail = "/Projects/Detail/";
const string question = "chi tiết dự án bố", folded = "chi tiet du an bo";
var failures = new List<string>();
var checks = 0;
void Check(bool ok, string message)
{
    checks++;
    if (!ok) failures.Add(message);
}

async Task<ChatbotResponse> Ask(string text, string? pending = null)
{
    // A new request must observe the editor's last commit without restarting the site.
    using var reader = new RoboticsDbContext(options);
    var chat = new RoboticsAssistantService(new(new RoboticsDataService(reader), config),
        new(http, config), config, NullLogger<RoboticsAssistantService>.Instance);
    var result = await chat.ReplyAsync(text, [], null, default, pending);
    Check(!System.Text.Json.JsonSerializer.Serialize(result).Contains("NONPUBLIC"), "Non-public data in " + text);
    return result;
}

async Task Expect(string text, ProjectItem item, string? fact = null, string? pending = null)
{
    var result = await Ask(text, pending);
    var url = detail + item.Slug;
    Check(result.RelatedLinks.SequenceEqual([url]) && result.Sources.Select(s => s.Url).SequenceEqual([url]) &&
        result.Reply.Contains(fact ?? item.ShortDescription) && (fact != null || result.Reply.Contains(item.Title)),
        $"{text} => expected {url}, got {result.Mode} {string.Join(", ", result.RelatedLinks)} {result.Reply}");
}

var shortName = new ProjectItem { Title = "Mơ", Slug = "sample-42", ShortDescription = "Camera MX-42" };
var uploaded = new ProjectItem { Title = "tao là bố", Slug = "tao-la-bo", ShortDescription = "Servo AX-17", LeadResearcher = "Lê An" };
var draft = new ProjectDraft { Id = Guid.NewGuid() };
draft.SaveContent(new ProjectItem { Title = uploaded.Title, Slug = uploaded.Slug, ShortDescription = "NONPUBLIC draft" });
editor.ProjectDrafts.Add(draft);
editor.Projects.Add(shortName);
ProjectItem PrivateItem(string key) => new() { Title = "Bố NONPUBLIC " + key, Slug = "NONPUBLIC-" + key };
editor.Projects.Add(PrivateItem("hidden")).Property(p => p.IsHidden).CurrentValue = true;
editor.Projects.Add(PrivateItem("scheduled")).Property(p => p.PublishUtc).CurrentValue = DateTime.UtcNow.AddDays(1);
editor.Projects.Add(PrivateItem("deleted")).Property(p => p.DeletedUtc).CurrentValue = DateTime.UtcNow;
await editor.SaveChangesAsync();
var unpublished = await Ask(question);
Check(!unpublished.RelatedLinks.Contains(detail + uploaded.Slug) && !unpublished.Suggestions.Any(s => s.Contains(uploaded.Title)),
    "Draft appeared before publication");
await Expect("chi tiết dự án Mơ", shortName);

editor.Projects.Add(uploaded);
await editor.SaveChangesAsync();
await Expect(question, uploaded);
await Expect(folded, uploaded);

// Removing Vietnamese accents turns both "bố" and "bộ" into "bo".
var agv = LabProjectContent.GetProjects().Single(p => p.Title == "Robot AGV vận chuyển nội bộ");
editor.Projects.Add(agv);
await editor.SaveChangesAsync();
await Expect(question, uploaded);
await Expect("details of project Bố", uploaded);
await Expect("Cho t xem chi tiết dự án bố nhé", uploaded);
await Expect("dự án bố", uploaded);
await Expect("Chi tiết dự án tao là bố", uploaded);
await Expect("dự án bố do ai phụ trách?", uploaded, "Lê An");
await Expect("project Bố details", uploaded);
await Expect("Ai phụ trách dự án bố?", uploaded, "Lê An");
await Expect("Who leads project Bố?", uploaded, "Lê An");
await Expect("chi tiết dự án bộ", agv);
var choice = await Ask(folded);
var index = choice.Suggestions.FindIndex(s => s.Contains(uploaded.Title));
Check(choice.Mode == "clarify" && choice.Suggestions.Count == 2 && index >= 0 && choice.Suggestions.Any(s => s.Contains(agv.Title)),
    $"Ambiguous name should offer both public titles, got {choice.Mode} {string.Join(", ", choice.Suggestions)}");
if (index >= 0) await Expect((index + 1).ToString(), uploaded, pending: folded);

editor.Entry(uploaded).Property(p => p.IsHidden).CurrentValue = true;
await editor.SaveChangesAsync();
await Expect(folded, agv);
var absent = await Ask(question);
Check(absent.Mode != "out_of_scope" && !absent.RelatedLinks.Contains(detail + agv.Slug),
    "An explicitly accented query for a removed title matched a different word.");

var longText = new ProjectItem { Title = "Cánh tay Z7", Slug = "arm-z7", DetailedDescription = "Thử nghiệm cảm biến Z7" };
editor.Projects.Add(longText);
await editor.SaveChangesAsync();
await Expect("chi tiết dự án Z7", longText, longText.DetailedDescription);

async Task ExpectItem(string text, string title, string url)
{
    var result = await Ask(text);
    Check(result.Reply.Contains(title) && result.RelatedLinks.SequenceEqual([url]) &&
        result.Sources.Select(s => s.Url).SequenceEqual([url]),
        $"{text} => expected {title} at {url}, got {result.Mode} {string.Join(", ", result.RelatedLinks)} {result.Reply}");
}
async Task ExpectUnlisted(string text, string title, string url)
{
    var result = await Ask(text);
    Check(!result.Reply.Contains(title) && !result.Suggestions.Any(s => s.Contains(title)) &&
        !result.RelatedLinks.Contains(url) && !result.Sources.Any(s => s.Url == url),
        $"Unpublished item found for {text}");
}

var article = new KnowledgeArticle {
    Title = "Mắt robot V5", Slug = "mat-robot-v5", Author = "Mai Anh",
    Summary = "Hiệu chỉnh ống kính cho robot.", ReviewStatus = ArticleReviewStatus.Pending
};
var issue = new MagazineIssue {
    Name = "Cánh Én", Number = 7, ReleaseDate = new(2025, 3, 1), Topic = "Robot bay", IsPublished = false
};
editor.Articles.Add(article);
editor.MagazineIssues.Add(issue);
await editor.SaveChangesAsync();
var articleUrl = "/Knowledge/Detail/" + article.Slug;
var issueUrl = "/tap-chi/" + issue.Id;
await ExpectUnlisted("chi tiết bài viết V5", article.Title, articleUrl);
await ExpectUnlisted("chi tiết tạp chí Én", issue.Name, issueUrl);

article.ReviewStatus = ArticleReviewStatus.Published;
issue.IsPublished = true;
issue.Entries.Add(new MagazineEntry { ArticleId = article.Id, Position = 1 });
// Older issues are still public even when they disappear from the homepage.
foreach (var month in new[] { 4, 5, 6 })
    editor.MagazineIssues.Add(new MagazineIssue {
        Name = "Robot công nghiệp", Number = month + 4, Topic = $"Bản tin tháng {month}",
        ReleaseDate = new(2025, month, 1), IsPublished = true
    });
var doc = new LabDocGuide {
    Title = "Lắp đặt camera K2", Description = "Sơ đồ đấu nối.", DownloadOrViewUrl = "/uploads/docs/k2.pdf"
};
var paper = new ResearchPublication {
    Title = "Định vị bằng thẻ X4", Year = 2025, Authors = "Lê An", Abstract = "Đánh giá sai số định vị trong kho."
};
editor.Documents.Add(doc);
editor.Publications.Add(paper);
await editor.SaveChangesAsync();
var docUrl = $"/Docs#doc-{doc.Id}";
var paperUrl = $"/Research#paper-{paper.Id}";
foreach (var (title, url, vi, en) in new[] {
    (article.Title, articleUrl, "chi tiết bài viết V5", "details of article V5"),
    (doc.Title, docUrl, "chi tiết tài liệu K2", "details of document K2"),
    (paper.Title, paperUrl, "chi tiết công bố X4", "details of publication X4"),
    (issue.Name, issueUrl, "chi tiết tạp chí Én", "details of magazine Én")
})
{
    await ExpectItem(vi, title, url);
    await ExpectItem(en, title, url);
    await ExpectItem(title, title, url);
}

doc.Title = "Hiệu chuẩn camera K2";
issue.IsPublished = false;
await editor.SaveChangesAsync();
await ExpectItem("chi tiết tài liệu K2", doc.Title, docUrl);
await ExpectUnlisted("chi tiết tạp chí Én", issue.Name, issueUrl);

// Run the actual save hook and background worker. No chat request triggers these checks.
var observedOptions = new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
    .UseInMemoryDatabase("monitored-catalog").Options;
using var provider = new ServiceCollection()
    .AddLogging()
    .AddSingleton<IConfiguration>(config)
    .AddSingleton(new GeminiChatClient(http, config))
    .AddSingleton<ChatCatalogRepairs>()
    .AddScoped<RoboticsAssistantService>()
    .AddScoped<RoboticsDbContext>(_ => new MySqlRoboticsDbContext(observedOptions))
    .AddScoped<RoboticsDataService>().AddScoped<RoboticsChatKnowledge>()
    .BuildServiceProvider();
var events = new ScanLog();
using var worker = new ChatCatalogMonitor(provider.GetRequiredService<IServiceScopeFactory>(), events);
using var writer = new MySqlRoboticsDbContext(observedOptions);
worker.Observe(writer);
await worker.StartAsync(default);
try
{
    await events.ExpectCount(0);
    writer.Projects.Add(new ProjectItem { Title = "Cánh tay A1", Slug = "arm-a1" });
    writer.Articles.Add(new KnowledgeArticle { Title = "So sánh ArUco và AprilTag cho định vị robot AGV", Slug = "markers", ReviewStatus = ArticleReviewStatus.Published });
    writer.Documents.Add(new LabDocGuide { Title = "Tiêu chuẩn ISO 3691-4" });
    writer.Publications.Add(new ResearchPublication { Title = "Đo độ sâu" });
    var watched = new MagazineIssue { Name = "Robot cộng tác", Number = 9, IsPublished = true };
    writer.MagazineIssues.Add(watched);
    await writer.SaveChangesAsync();
    await events.ExpectCount(5);
    watched.IsPublished = false;
    writer.SaveChanges();
    await events.ExpectCount(4);
}
finally { await worker.StopAsync(default); }

if (failures.Count > 0) throw new Exception(string.Join(Environment.NewLine, failures));
Console.WriteLine($"{checks} live catalog checks and 3 automatic scans passed.");

sealed class ScanLog : ILogger<ChatCatalogMonitor>
{
    private readonly Channel<string> _log = Channel.CreateUnbounded<string>();
    public IDisposable? BeginScope<T>(T state) where T : notnull => null;
    public bool IsEnabled(LogLevel level) => true;
    public void Log<T>(LogLevel level, EventId id, T state, Exception? error, Func<T, Exception?, string> format)
        => _log.Writer.TryWrite(format(state, error));
    public async Task ExpectCount(int count)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var line = await _log.Reader.ReadAsync(timeout.Token);
        if (!line.Contains($"matched all {count} public")) throw new Exception(line);
    }
}

sealed class NoNetwork : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
        throw new InvalidOperationException("Catalog lookup attempted a network call.");
}
