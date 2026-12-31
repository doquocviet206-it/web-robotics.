#:project ..
#:package Microsoft.EntityFrameworkCore.InMemory@10.0.15
#:property TargetFramework=net10.0
#:property PublishAot=false

// Offline regression checks using only public records and an isolated in-memory database.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

using var db = new RoboticsDbContext(new DbContextOptionsBuilder<RoboticsDbContext>()
    .UseInMemoryDatabase("chat-language").Options);
db.Projects.AddRange(LabProjectContent.GetProjects());
db.Documents.Add(new LabDocGuide { Title = "AGV Manual" });
db.Projects.Add(new ProjectItem { Title = "Hidden AI", Slug = "hidden" }).Property(p => p.IsHidden).CurrentValue = true;
db.Projects.Add(new ProjectItem { Title = "AI Preview", Slug = "future" }).Property(p => p.PublishUtc).CurrentValue = DateTime.UtcNow.AddDays(2);
db.Projects.Add(new ProjectItem { Title = "AI Removed", Slug = "deleted" }).Property(p => p.DeletedUtc).CurrentValue = DateTime.UtcNow;
await db.SaveChangesAsync();

var config = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath("appsettings.json")).Build();
config["Chatbot:Gemini:ApiKey"] = "";
config["GEMINI_API_KEY"] = "";
var data = new RoboticsDataService(db);
using var store = new TranslationStore(new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
    .UseInMemoryDatabase("chat-translation").Options, new TestEnvironment(), NullLogger<TranslationStore>.Instance);
using var client = new HttpClient();
var service = new RoboticsAssistantService(new(data, config, translations: store), new(client, config),
    config, NullLogger<RoboticsAssistantService>.Instance);
var failures = new List<string>();
var count = 0;
const string path = "/Projects/Detail/";
string[] ai = [path + "lab-platform-oia", path + "lab-tai-tao-3d-vr", path + "lab-filmbot"];
void Check(bool ok, string message)
{
    count++;
    if (!ok) failures.Add(message);
}
async Task<ChatbotResponse> Ask(string q, string expected, ChatTurn[]? previous = null, string? language = null)
{
    var r = await service.ReplyAsync(q, previous ?? [], null, default, language: language);
    Check(r.Reply.Contains(expected, StringComparison.OrdinalIgnoreCase), $"{q} => {r.Mode}, expected {expected}, got {r.Reply}");
    return r;
}
foreach (var q in new[] { "Which projects use AI?", "What RoboLab projects utilize artificial intelligence technology?",
    "AI projects?", "ai projs", "projects using AI", "AI pj?", "How many AI projects are there?", "A.I. projects?" })
{
    var r = await Ask(q, "3 published projects");
    Check(r.RelatedLinks.SequenceEqual(ai) && r.Reply.Contains("building components") && r.Reply.Contains("webcam") &&
        r.Reply.Contains("proximity") && !r.Reply.Contains("Tái tạo"), q + " => " + r.Reply);
}
foreach (var q in new[] { "dự án nào ứng dụng AI?", "ds da ai", "ĐA nào sd AI", "du an nao su dung tri tue nhan tao",
    "bn da dung ai", "d.a nào có công nghệ AI?", "sp nao dung ai" })
{
    var r = await Ask(q, "3 dự án");
    Check(r.RelatedLinks.SequenceEqual(ai), q + " => " + r.Reply);
}
const string helpQuestion = "tôi muốn sử dụng trang web phải sử dụng như thế nào";
foreach (var q in new[] { helpQuestion, "hướng dẫn sử dụng website", "dùng web này sao?",
    "cach sd web", "t mun sd trang web ntn", "web này có gì?", "chỉ mình cách dùng trang này",
    "Tôi muốn biết cách sử dụng website của RoboLab", "Muốn dùng trang web này thì làm sao?" })
{
    var guide = await Ask(q, "Tìm kiếm");
    Check(guide.Mode == "browse" && guide.RelatedLinks.SequenceEqual(["/Search", "/Projects", "/Knowledge", "/Docs"]),
        q + " => expected website guide links");
}
await Ask("Các bước?", "Tìm kiếm", [new("user", helpQuestion), new("model", "Hướng dẫn")]);
foreach (var q in new[] { "How do I use this website?", "How do I navigate the RoboLab site?", "website guide",
    "What can I do on this site?", "How do I get started with RoboLab?", "Can you show me how to use this site?" })
    await Ask(q, "Search", language: "vi");
foreach (var q in new[] { "How do I use the Amazon website?", "cách dùng web bán hàng", "how do I build a website?" })
    Check((await service.ReplyAsync(q, [], null, default)).Mode == "out_of_scope", q);
await Ask("How many projects does RoboLab have?", "4 projects");
await Ask("How many projects have been completed?", "0 completed projects");
await Ask("Project count?", "4 projects");
await Ask("What are RoboLab's projects?", "RoboLab projects");
await Ask("Any AI?", "3 published projects");
await Ask("Who leads the AI projects?", "Hồ Dân Bảo leads");
var noAi = await Ask("Which projects don't use AI?", "unconfirmed");
Check(noAi.RelatedLinks.SequenceEqual([path+"lab-robot-agv"]), "Negative filter");
await Ask("What technologies does Filmbot use?", "Computer Vision");
await Ask("AGV vs OIA?", "Platform OIA", language: "en");
await Ask("Tell me more about the project Robot AGV vận chuyển nội bộ", "AGV for internal transport");
await Ask("What is RoboLab?", "research lab");
await Ask("Who runs the lab?", "who runs RoboLab");
await Ask("What are your research fields?", "computer vision");
await Ask("Which AI projects are complete?", "No completed projects");
await Ask("Dự án AI nào đã hoàn thành?", "Không có dự án đã hoàn thành");
await Ask("AI projects by status", "In research");
await Ask("AI projects in progress?", "3 published projects");
await Ask("How many members does the lab have?", "members");
await Ask("AGV specs?", "0.3 m/s");
await Ask("OIA tech?", "MQTT");
await Ask("VR status?", "In research");
await Ask("Who leads Filmbot?", "Hồ Dân Bảo leads");
await Ask("Ai phụ trách AGV?", "Hồ Dân Bảo phụ trách");
await Ask("Who is in charge of VR?", "does not specify");
await Ask("Does AGV use AI?", "external AI camera");
await Ask("Which projects use ROS 2?", "AGV");
await Ask("What is SLAM?", "mapping");
await Ask("SLAM?", "mapping", language: "en");
await Ask("SLAM là gì?", "bản đồ", language: "en");
await Ask("How can I post a project?", "Save draft");
await Ask("Where can I find lab resources?", "resources");
await Ask("weather in Paris?", "I can only", language: "en");
ChatTurn[] list = [new("user", "AI projs?"), new("model", "3 published projects", ai)];
await Ask(helpQuestion, "Tìm kiếm", list, language: "en");
await Ask("What about AGV?", "external AI camera", list);
await Ask("Does it use AI?", "Which item", list);
await Ask("Which of these use AI?", "3 published projects", list);
foreach (var q in new[] { "second one?", "2nd", "2", "#2" })
{
    var r = await Ask(q, "3D architectural", list);
    Check(r.RelatedLinks.SequenceEqual([ai[1]]), q + " lost the displayed order");
}
ChatTurn[] one = [.. list, new("user","2"), new("model","3D", [ai[1]])];
await Ask("Who leads it?", "does not specify", one);
await Ask("specs?", "1:1", one);
await Ask("status?", "In research", one);
await Ask("what about OIA?", "10 Hz", [.. list, new("user","Filmbot specs?"), new("model","...", [ai[2]])]);
await Ask("Ai phụ trách?", "chưa ghi", one);
await Ask("What is the weather?", "I can only", one);
var ambiguous = await Ask("Who leads it?", "Which item", list);
Check(ambiguous.Suggestions.Count == 3, "Expected choices");
foreach (var q in new[] { "AI", "artificial intelligence", "trí tuệ nhân tạo", "AI projects", "Which projects use AI?",
    "ds da ai", "Dự án nào sử dụng AI?", "AI projs", "ĐA nào sd AI", "A.I. projects?" })
{
    var matches = ProjectSearch.Find(data.GetProjects(), q).Select(p => path + p.Slug);
    Check(matches.SequenceEqual(ai), "Project search " + q);
    var hits = new SiteSearch(data).Find(new(q), null, new(), "projects");
    Check(hits.Select(hit => hit.Url).SequenceEqual(ai) && hits.All(hit => hit.UsesAi), "Site search " + q);
}
Check(ProjectSearch.Find(data.GetProjects(), "", "Trí tuệ nhân tạo (AI)").Count() == 3, "Homepage AI filter");
foreach (var text in new[] { "Mai làm tài liệu", "Ai phụ trách xe?", "No AI", "Chưa sử dụng AI", "SLAM and Computer Vision" })
    Check(ProjectTechnology.AiEvidence(new() { ShortDescription = text }) == null, "False positive " + text);
foreach (var text in new[] { "YOLOv8", "neural network", "học sâu", "artificial intelligence", "Machine Learning" })
    Check(ProjectTechnology.AiEvidence(new() { KeyFeatures = [text] }) != null, "Missed " + text);
db.Projects.Add(new ProjectItem { Title = "AI Detector", Slug = "new", DetailedDescription = "Uses YOLOv8 for detection." });
await db.SaveChangesAsync();
var live = new RoboticsChatKnowledge(data, config, translations: store).Search("AI projects?", []);
Check(live.RelatedLinks.SequenceEqual([..ai, path+"new"]), "Newly published projects must appear automatically");
var edited = db.Projects.Single(p => p.Slug == "new");
foreach (var year in new[] { 2020, 2030 })
{
    edited.Year = year;
    await db.SaveChangesAsync();
    var homeLinks = data.GetLabOverview().Projects.Where(ProjectTechnology.UsesAi).Select(p => path+p.Slug).ToList();
    var chat = new RoboticsChatKnowledge(data, config, translations: store).Search("AI projects?", []);
    Check(homeLinks.SequenceEqual(chat.RelatedLinks), $"Chat must follow homepage order ({year})");
    Check(homeLinks.SequenceEqual(ProjectSearch.Find(data.GetProjects(), "AI").Select(p => path+p.Slug)), $"Grid order ({year})");
    Check(homeLinks.SequenceEqual(new SiteSearch(data).Find(new("AI projects"), null, new(), "projects").Select(h => h.Url)), $"Search order ({year})");
}
foreach (var project in db.Projects.Where(p => p.Slug != "new"))
    db.Entry(project).Property(p => p.IsPinned).CurrentValue = true;
await db.SaveChangesAsync();
var overview = data.GetLabOverview();
Check(overview.TotalProjects == 5 && overview.Projects.Count(ProjectTechnology.UsesAi) == 4, "Public homepage counts");
var pins = LabOverviewViewModel.SelectFeatured(overview.Projects);
Check(pins.Count == 4 && !pins.Any(p => p.Slug == "new"), "Unpinned project must stay out of the carousel");
foreach (var q in new[] { "Featured projects?", "Which projects are featured on the homepage?", "Dự án nổi bật trên trang chủ", "Featured AI projects?" })
{
    var result = new RoboticsChatKnowledge(data, config, translations: store).Search(q, []);
    var expected = pins.Where(p => !q.Contains("AI") || ProjectTechnology.UsesAi(p)).Select(p => path+p.Slug);
    Check(result.RelatedLinks.Where(link => link.StartsWith(path)).SequenceEqual(expected), $"{q}: {result.Reply}");
}
if (failures.Count > 0) throw new Exception(string.Join("\n", failures));
Console.WriteLine($"{count} bilingual project, follow-up and search checks passed.");

sealed class TestEnvironment : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Testing";
    public string ApplicationName { get; set; } = "ChatLanguageChecks";
    public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
