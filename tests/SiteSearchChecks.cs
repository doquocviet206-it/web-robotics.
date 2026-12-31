#:project ..
#:package Microsoft.EntityFrameworkCore.Sqlite@10.0.12
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/SiteSearchChecks.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using web_robotics.Controllers;
using web_robotics.Data;
using web_robotics.Models;

using var db = new RoboticsDbContext(new DbContextOptionsBuilder<RoboticsDbContext>()
    .UseSqlite("Data Source=:memory:").Options);
db.Database.OpenConnection();
db.Database.EnsureCreated();
var controller = new SearchController(null!, new(db));
var article = new KnowledgeArticle
{
    Title = "Điều khiển động cơ", Slug = "dieu-khien", Category = "Robotics", Author = "Trần Minh",
    Tags = ["PID"], ContentMarkdown = "<!--rl1:0,0,800,20,1,0-->\n" + new string('x', 360)
        + " Cầu phân áp trên vi mạch.\n![Ảnh nguyên lý](/uploads/privatefilename.png)"
};
var pending = new KnowledgeArticle { Slug = "pending", Title = "Matkhau", ReviewStatus = ArticleReviewStatus.Pending };
db.Articles.AddRange(article, pending, new() { Title = "Bài học ROS 2", Slug = "ros", Summary = "Động cơ" });
var hidden = new ProjectItem { Title = "Matkhau", Slug = "hidden" };
db.Projects.AddRange(hidden, new()
{
    Title = "Xe tự hành", Slug = "agv", DetailedDescription = "Cảm biến hồng ngoại",
    ImageUrl = "/uploads/projects/guide.pdf", ImageContent = "Matkhau"
});
db.Entry(hidden).Property(p => p.IsHidden).CurrentValue = true;
db.Documents.Add(new() { Title = "Sổ tay", TargetAudience = "Kỹ sư cơ khí", Category = "Hồ sơ" });
db.Publications.Add(new() { Title = "Bộ lọc", JournalOrConference = "Diễn đàn tự động hóa", Doi = "10.88/doi-65", Year = 2025 });
db.SaveChanges();
MagazineIssue Issue(int number, bool published = true) => new()
{
    Name = published ? "Điện tử" : "Matkhau", Number = number, IsPublished = published,
    ReleaseDate = new DateOnly(2025, 3, number), Topic = "Thị giác máy tính", Editor = "Nguyễn An",
    Introduction = "Kỹ thuật tích hợp", Version = Guid.NewGuid()
};
var issue = Issue(1);
issue.Entries.Add(new() { ArticleId = article.Id });
issue.Entries.Add(new() { ArticleId = pending.Id, Position = 1 });
db.MagazineIssues.AddRange(issue, Issue(2), Issue(3), Issue(10), Issue(15, false));
db.SaveChanges();

SearchViewModel Search(string q, string? filter = null, TimeFilter? time = null) =>
    (SearchViewModel)((ViewResult)controller.Index(q, filter, null, time ?? new())).Model!;
List<SearchSuggestion> Tips(string q) => (List<SearchSuggestion>)((JsonResult)controller.Suggest(q)).Value!;
static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}
foreach (var q in new[] { "kiến thức", "KIEN   THUC", "cho t xem kien thuc", "cho xem kien thuc",
    "kiến thức ở đâu?", "tôi muốn tìm hiểu về kiến thức", "knowledge" })
{
    Check(Search(q).TotalMatches == 2 && Tips(q).First().Url == "/Knowledge", q);
}
foreach (var q in new[] { "điều khiển", "dieu khien", "bai viet ve dieu khien", "trần minh", "tim bai viet PID" })
    Check(Search(q).Results.First().Url == "/Knowledge/Detail/dieu-khien" && Tips(q).First().Url == Search(q).Results.First().Url, q);
Check(Search("bài viết về động cơ").Results.First().Title == article.Title, "Title ranking");
Check(Search("ROS2").Results.Single().Title.EndsWith("ROS 2"), "ROS variants");
Check(Search("du an hong ngoai").Results.Single().Url == "/Projects/Detail/agv", "Project body");
Check(Search("cho t 1 so du an da trien khai").Results.Single().Url == "/Projects/Detail/agv", "Short request");
Check(Search("tai lieu co khi").Results.Single().Url.StartsWith("/Docs#doc-"), "Document audience");
Check(Search("10.88/doi-65").Results.Single().Url.StartsWith("/Research#paper-"), "DOI");
Check(Search("tap chi").TotalMatches == 4 && Tips("tạp chí").First().Url == "/tap-chi", "All published issues");
Check(Search("tap chi so 1").Results.Single().Url == $"/tap-chi/{issue.Id}", "Issue number");
Check(Search("tạp chí RoboLab số 01").Results.Single().Detail == "Số 1", "Branded issue number");
Check(Search("tap chi", "knowledge").Filter == "magazines", "New query changes previous scope");
Check(Search("???").TotalMatches == 0 && Tips("???").Count == 0, "Punctuation-only input");
Check(Search("tap chi cua nguyen an").TotalMatches == 4 && Search("magazine computer vision").TotalMatches == 4, "Editorial metadata");
Check(Search("tap chi tich hop").TotalMatches == 4, "Magazine intro");
Check(Search("tap chi", time: new() { Period = "custom", From = "2025-03-02", To = "2025-03-03" }).TotalMatches == 2, "Date range");
Check(Search("cau phan ap").Results.Count == 2 && Search("cau phan ap").Results.All(h => h.Summary.Contains("Cầu phân áp")), "Body excerpts");
Check(Search("cau phan ap", "magazines").Results.Single().Url == $"/tap-chi/{issue.Id}", "Magazine body");
Check(Search("rl1").TotalMatches == 0 && Search("privatefilename").TotalMatches == 0, "Editor data");
Check(Search("matkhau").TotalMatches == 0 && Tips("matkhau").Count == 0, "Private content");
Check(Search("lien he").Results.First().Url == "/Home/Contact", "Contact page");
article.ReviewStatus = ArticleReviewStatus.Rejected;
db.SaveChanges();
Check(Search("cau phan ap").TotalMatches == 0 && Tips("cau phan ap").Count == 0, "Withdrawn article");
issue.IsPublished = false;
db.SaveChanges();
Check(Search("tap chi").TotalMatches == 3 && Search("tap chi so 1").TotalMatches == 0, "Withdrawn magazine");
Console.WriteLine("Site search checks passed.");
