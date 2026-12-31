#:project ..
#:package Microsoft.EntityFrameworkCore.InMemory@10.0.15
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run -c Release --file tests/WebsiteHelpChecks.cs
// Check the actual assistant pipeline with an isolated catalog and no network.
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using web_robotics.Data;
using web_robotics.Services;

using var db = new RoboticsDbContext(new DbContextOptionsBuilder<RoboticsDbContext>()
    .UseInMemoryDatabase("website-help").Options);
var config = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath("appsettings.json")).Build();
config["Chatbot:Gemini:ApiKey"] = "test-key";
var offline = new Offline();
using var client = new HttpClient(offline);
RoboticsAssistantService Assistant(AdminAccount? account = null)
{
    var context = new DefaultHttpContext();
    if (account != null) context.User = AdminAccess.CreatePrincipal(account);
    var knowledge = new RoboticsChatKnowledge(new RoboticsDataService(db), config, new HttpContextAccessor { HttpContext = context });
    return new(knowledge, new(client, config), config, NullLogger<RoboticsAssistantService>.Instance);
}
var assistant = Assistant();
var failures = new List<string>();
var checks = 0;
void Check(bool ok, string message)
{
    checks++;
    if (!ok) failures.Add(message);
}
const string login = "/tai-khoan/dang-nhap", profile = "/tai-khoan/ho-so/chinh-sua", forgot = "/tai-khoan/quen-mat-khau";
const string contact = "/Home/Contact", articles = "/Knowledge", docs = "/Docs", project = "/Projects";
var cases = new (string question, string url, string fragment)[] {
    ("tôi muốn sử dụng trang web phải sử dụng như thế nào", "/Search", "Tìm kiếm"),
    ("sd web ntn", project, "Dự án"),
    ("sd wed ntn", "/Search", "Tìm kiếm"),
    ("cách sử dụng trang wed này", "/Search", "Tìm kiếm"),
    ("wed này dùng để làm gì", "/Search", "Tìm kiếm"),
    ("Trang web này dùng để làm gì?", project, "Tìm kiếm"),
    ("What is this website for?", docs, "Search"),
    ("What can I do here?", project, "Search"),
    ("Web này có mất phí không?", "/Search", "miễn phí"),
    ("Is the website free to use?", "/Search", "for free"),
    ("Do I need to register to read articles?", "/Search", "without signing in"),
    ("Can I download documents without an account?", "/Search", "External links"),
    ("Xem dự án có cần đăng nhập không?", "/Search", "không cần đăng nhập"),
    ("How do I bookmark a project?", "/", "browser"),
    ("How do I navigate the RoboLab site?", docs, "Search"),
    ("Đổi sang tiếng Anh ntn?", "/", "VI"),
    ("How do I switch languages?", "/", "English"),
    ("How can I view the site in English?", "/", "English"),
    ("Xem trang web bằng tiếng Anh", "/", "tiếng Anh"),
    ("bật chế độ tối", "/", "mặt trăng"),
    ("dark mode", "/", "moon"),
    ("menu ở đâu?", "/", "menu"),
    ("Where is the mobile menu?", "/", "header"),
    ("Where is the contact page?", contact, "RoboLab"),
    ("Trang liên hệ nằm ở đâu?", contact, "RoboLab"),
    ("Go back to the home page", "/", "homepage"),
    ("Where can I view the projects?", project, "project"),
    ("Where can I read the latest articles?", articles, "published"),
    ("How do I open the documents page?", docs, "published"),
    ("xóa lịch sử chat", "/", "Cuộc trò chuyện mới"),
    ("Start a new chat", "/", "draft"),
    ("chat xuống dòng ntn", "/", "Shift"),
    ("How do I stop the chatbot?", "/", "stop"),
    ("Dừng chatbot trả lời thế nào?", "/", "nút vuông"),
    ("Chatbot không trả lời", "/Search", "Thử lại"),
    ("Is my chat private?", contact, "Gemini"),
    ("Tìm theo tác giả", "/Search", "tác giả"),
    ("How do I filter search results by date?", "/Search", "Time"),
    ("không tìm thấy kết quả", "/Search", "bộ lọc"),
    ("lọc dự án theo trạng thái", project, "Trạng thái"),
    ("How do I filter projects?", project, "status"),
    ("tìm bài viết theo cấp độ", articles, "Cấp độ"),
    ("How do I filter articles by level?", articles, "beginner"),
    ("lọc công bố theo năm", "/Research", "năm"),
    ("Copy DOI", "/Research", "Copy DOI"),
    ("Tìm tài liệu theo tên", docs, "từ khóa"),
    ("How do I search documents?", docs, "category"),
    ("Tải tài liệu về máy", docs, "Tải về"),
    ("Sao không có nút xem trước?", docs, "PDF"),
    ("How do I preview a Word document?", docs, "PDF"),
    ("Phóng to tài liệu", docs, "mũi tên"),
    ("How do I change pages in the document reader?", docs, "arrows"),
    ("Đọc tạp chí toàn màn hình", "/tap-chi", "toàn màn hình"),
    ("How do I download the magazine?", "/tap-chi", "PDF"),
    ("Tạo tài khoản ntn", "/tai-khoan/dang-ky", "tên đăng nhập"),
    ("How do I register?", "/tai-khoan/dang-ky", "username"),
    ("dn tk", login, "đăng nhập"),
    ("Can I log in with Google?", login, "Google"),
    ("đổi mk", "/tai-khoan/doi-mat-khau", "mật khẩu"),
    ("How do I change my password?", "/tai-khoan/doi-mat-khau", "password"),
    ("không nhận được email đặt lại mật khẩu", forgot, "thư rác"),
    ("I didn't get a password reset email", forgot, "spam"),
    ("đổi avatar", profile, "2 MB"),
    ("How do I edit my profile?", profile, "Save"),
    ("đăng xuất ở đâu", profile, "Đăng xuất"),
    ("logout", profile, "Sign out"),
    ("How do I delete my account?", contact, "administrator"),
    ("đăng bình luận sao", articles, "Đăng bình luận"),
    ("Do I need to sign in to comment?", login, "Sign in"),
    ("trả lời cmt ntn", project, "Trả lời"),
    ("How do I reply to a comment?", articles, "Reply"),
    ("thu hồi cmt", project, "Thu hồi"),
    ("Can I edit my comment?", articles, "no edit"),
    ("How do I post an article?", "/tai-khoan/chia-se-kien-thuc", "article"),
    ("sửa bài viết", login, "Xem trước"),
    ("Bài viết của tôi đã được duyệt chưa?", "/tai-khoan/nguoi-dung", "duyệt"),
    ("Where do I check my submissions?", "/tai-khoan/nguoi-dung", "submissions"),
    ("Làm sao để đăng dự án?", login, "Lưu bản nháp"),
    ("How do I export a project report?", login, "Excel"),
    ("Làm sao vào trang quản trị?", contact, "quản trị viên"),
    ("Where is the admin panel?", contact, "administrators"),
    ("Tạo số tạp chí", login, "xem trước"),
    ("How do I report a bug?", contact, "form"),
    ("cách gửi lời nhắn", contact, "email"),
    ("Liên hệ chuyển giao dự án", contact, "chuyển giao"),
    ("How do I join RoboLab?", contact, "joining"),
};
foreach (var (q, url, fragment) in cases)
{
    var response = await assistant.ReplyAsync(q, [], null, default);
    Check(response.Mode == "browse" && response.RelatedLinks.Contains(url) &&
        response.Reply.Contains(fragment, StringComparison.OrdinalIgnoreCase) &&
        response.RelatedLinks.SequenceEqual(response.Sources.Select(x => x.Url)) &&
        response.RelatedLinks.All(x => x.StartsWith('/') && !x.StartsWith("//") && !x.Contains("quan-tri-noi-bo")),
        $"{q} => {response.Mode} {string.Join(',', response.RelatedLinks)} {response.Reply[..Math.Min(88, response.Reply.Length)]}");
}
// An identity question should introduce the lab, even after a different task
// in another language. A list of navigation links alone is insufficient.
async Task CheckIdentity(string q, bool vietnamese, ChatTurn[] history)
{
    var response = await assistant.ReplyAsync(q, history, null, default);
    Check(response.Mode == "browse" && response.RelatedLinks.Contains(project) &&
        response.Sources.Any(s => s.Url == project) &&
        response.Reply.Contains("RoboLab", StringComparison.OrdinalIgnoreCase) &&
        response.Reply.Contains("robot", StringComparison.OrdinalIgnoreCase) &&
        response.Reply.Any(c => c > 127 && char.IsLetter(c)) == vietnamese,
        $"Site identity: {q} ({history.Length} prior turns) => {response.Mode} {response.Reply[..Math.Min(100, response.Reply.Length)]}");
}
foreach (var q in new[] { "day la wed gi", "Đây là web gì vậy?", "đây là trang web gì", "web này là gì?",
    "wed nay la j", "trang này là trang gì", "web này nói về gì?" })
    await CheckIdentity(q, true, []);
foreach (var q in new[] { "What site is this?", "What is this website?", "What's this site about?", "what website is this" })
    await CheckIdentity(q, false, []);
// Combine spelling, word order and language changes, including the real client's
// generic browse history. The previous reply must not supply the answer text.
ChatTurn[] afterEnglish = [new("user", "How do I log in?"), new("model", "Sign in", [login])];
ChatTurn[] afterIntro = [new("user", "day la wed gi"), new("model", "Đã hiển thị hướng dẫn hoặc danh sách.", [])];
await CheckIdentity("day la wed gi", true, afterEnglish);
foreach (var noun in new[] { "web", "wed", "wep", "trang web", "trang wed", "website" })
    foreach (var q in new[] { $"cho hỏi đây là {noun} gì ạ?", $"{noun} j v", $"{noun} này là {noun} gì?", $"{noun} nay de lam gi?" })
        await CheckIdentity(q, true, afterEnglish);
foreach (var noun in new[] { "site", "website", "web site", "webiste" })
    foreach (var q in new[] { $"Which {noun} am I on?", $"What is this {noun} used for?", $"Tell me about this {noun}" })
        await CheckIdentity(q, false, afterIntro);
foreach (var q in new[] { "dùng thế nào?", "nó dùng để làm gì?", "how do I use it?" })
{
    var usage = await assistant.ReplyAsync(q, afterIntro, null, default);
    Check(usage.Mode == "browse" && usage.RelatedLinks.Contains("/Search") &&
        usage.Reply.Contains(q.StartsWith("how") ? "without signing in" : "không cần đăng nhập"), "Site follow-up: " + q);
}
foreach (var q in new[] { "How do I log in to Facebook?", "cách đăng ký tài khoản Shopee", "How do I comment on YouTube?",
    "How do I use the Amazon website?", "Shopee là trang wed gì?", "What is the Amazon website?",
    "Cách tạo website bán hàng", "What day is Wed?", "What's the weather today?", "day la wed ban hang gi",
    "What is the Acme website about?", "how do I build a web site?" })
    Check((await assistant.ReplyAsync(q, [], null, default)).Mode == "out_of_scope", "Unrelated question: " + q);
var combo = await assistant.ReplyAsync("Đăng ký tài khoản rồi đăng bình luận", [], null, default);
Check(combo.RelatedLinks.Contains("/tai-khoan/dang-ky") && combo.RelatedLinks.Contains(articles), "Two tasks");
var followup = await assistant.ReplyAsync("How do I do that?",
    [new("user", "Withdraw a comment"), new("model", "Use a fake link")], null, default);
Check(followup.RelatedLinks.Contains(project) && followup.Reply.Contains("Withdraw"), "Follow-up");
foreach (var question in new[] { "Có tính năng nào khác trên website này?", "Can I customize my dashboard on this site?" })
{
    var result = await assistant.ReplyAsync(question, [], null, default);
    Check(result.Mode == "clarify" && result.Suggestions.Count > 0, "Clarification: " + question);
    var choice = await assistant.ReplyAsync("1", [], null, default, question);
    Check(choice.RelatedLinks.Contains("/Search"), "Clarification link: " + question);
}
var member = Assistant(new AdminAccount { Role = AdminAccount.User, ContentPermissions = 0 });
var denied = await member.ReplyAsync("How can I export project reports?", [], null, default);
Check(denied.RelatedLinks.Contains(contact) && !denied.Reply.Contains("Excel"), "Member export permissions");
var admin = Assistant(new AdminAccount { Role = AdminAccount.Administrator });
var adminHelp = await admin.ReplyAsync("Đổi tên website", [], null, default);
Check(adminHelp.RelatedLinks.Contains("/tai-khoan/nguoi-dung") && adminHelp.Reply.Contains("Giao diện web"), "Admin site settings");
var export = await admin.ReplyAsync("Xuất báo cáo dự án", [], null, default);
Check(export.RelatedLinks.Contains("/tai-khoan/nguoi-dung") && export.Reply.Contains("Excel"), "Admin project report");
Check(offline.Calls == 0, $"Unexpected model requests: {offline.Calls}");
if (failures.Count > 0) throw new Exception(string.Join(Environment.NewLine, failures));
Console.WriteLine($"{checks} website help checks passed.");

sealed class Offline : HttpMessageHandler
{
    internal int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        throw new HttpRequestException("No external requests in this suite.");
    }
}
