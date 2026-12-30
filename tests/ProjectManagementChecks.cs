#:project ..
#:package Microsoft.EntityFrameworkCore.Sqlite@10.0.12
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/ProjectManagementChecks.cs
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using web_robotics.Controllers;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

static void Check(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
}

var http = new DefaultHttpContext();
http.Request.Form = new FormCollection(new());
void SetLevel(ContentAccess level) => http.User = AdminAccess.CreatePrincipal(
    new AdminAccount { Id = 1, Username = "Test", Role = AdminAccount.Editor, ContentPermissions = (int)level });
SetLevel(ContentAccess.Manage);
// Exercise the production audit hook on an isolated, in-memory database.
using var db = new MySqlRoboticsDbContext(new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
    .UseSqlite("Data Source=:memory:").Options, new HttpContextAccessor { HttpContext = http });
db.Database.OpenConnection();
db.Database.EnsureCreated();
var data = new RoboticsDataService(db);
var controller = new AdminController(db, NullLogger<AdminController>.Instance, null!, new ReviewListUpdates(), data)
{
    ControllerContext = new ControllerContext { HttpContext = http },
    TempData = new TempDataDictionary(http, new TestTempData())
};
var robot = new ProjectItem {
    Title = "Cánh tay thử nghiệm", Slug = "arm", Category = "Robotics", Year = 2025,
    LeadResearcher = "Nguyễn An", Status = "Đang nghiên cứu", TechStack = "ROS"
};
var second = new ProjectItem { Title = "Xe tự hành", Slug = "agv", Year = 2024 };
db.Projects.AddRange(robot, second);
db.SaveChanges();
var draft = new ProjectDraft { Id = Guid.NewGuid(), ProjectId = robot.Id };
draft.SaveContent(robot);
db.ProjectDrafts.Add(draft);
db.ProjectComments.Add(new ProjectComment { ProjectId = robot.Id, Content = "Review" });
db.SaveChanges();

async Task<ProjectManagement> List(ProjectFilters filter) =>
    (ProjectManagement)((ViewResult)await controller.Index("projects", filters: filter)).Model!;
void Change(string operation, params int[] ids)
{
    Check(controller.ProjectAction(ids, operation, new()) is RedirectToActionResult, operation);
    db.ChangeTracker.Clear();
}
var filtered = await List(new() { Q = "canh an", Category = "Robotics", Year = 2025,
    Lead = "Nguyễn An", Status = robot.Status });
Check(filtered.Rows.Single().Id == robot.Id, "Combined filters and accent-insensitive search");
Check(filtered.ActiveCount == 2 && filtered.Total == 1, "All tab count must be independent of filters");
Check((await List(new() { Sort = "year" })).Rows.First().Id == second.Id, "Year sort");
Change("pin", robot.Id);
Check(LabOverviewViewModel.SelectFeatured(data.GetProjects()).Single().Id == robot.Id, "Homepage pin");
Check(data.GetProjectUpdatedDates().ContainsKey(robot.Id), "Update timestamp");
Change("hide", robot.Id);
Check(!db.PublicProjects.Any(p => p.Id == robot.Id), "Hidden project still public");
Check((await List(new() { Visibility = "hidden" })).Rows.Single().IsPinned, "Hidden pin was lost");
Check(controller.DeleteSelected("projects", [robot.Id, second.Id]) is RedirectToActionResult, "Bulk delete");
db.ChangeTracker.Clear();
var trash = await List(new() { Trash = true });
Check(!data.GetProjects().Any() && trash.Total == 2 && trash.ActiveCount == 0, "Trash isolation");
Check(await controller.ReviewProject(draft.Id) is NotFoundResult, "Draft remained in review");
SetLevel(ContentAccess.Edit);
Check(await controller.Index("projects", filters: new() { Trash = true }) is ForbidResult, "Trash access");
Check(await controller.ProjectPreview(robot.Id) is NotFoundResult, "Trash preview access");
Check(controller.ProjectAction([robot.Id], "restore", new()) is ForbidResult, "Restore permission");
SetLevel(ContentAccess.Manage);
Change("restore", robot.Id, second.Id);
Check(db.ProjectComments.Count() == 1 && await controller.ReviewProject(draft.Id) is ViewResult, "Restore dependents");
Check(data.GetProjects().Single().Id == second.Id, "Restoring a hidden project exposed it");
Check(await controller.SaveProject(draft.ReadContent(), null, null, draft.Id, draft.Revision, publish: true)
    is RedirectToActionResult && !db.ProjectDrafts.Any(), "Publish restored draft");
Check(db.Projects.AsNoTracking().Any(p => p.Id == robot.Id && p.IsHidden && p.IsPinned), "Draft overwrote live state");
Change("show", robot.Id);
Check(LabOverviewViewModel.SelectFeatured(data.GetProjects()).Single().Id == robot.Id, "Show pinned project");
Change("unpin", robot.Id);
Check(!LabOverviewViewModel.SelectFeatured(data.GetProjects()).Any(), "Unpinned project remained featured");
Check(db.Changes.Any(c => c.Operation == "Khôi phục"), "Missing restore audit");

ProjectItem Current() => db.Projects.AsNoTracking().Single(p => p.Id == robot.Id);
void Apply(string operation, ProjectChange change, params int[] ids)
{
    controller.ProjectAction(ids.Length > 0 ? ids : [robot.Id], operation, new(), change);
    db.ChangeTracker.Clear();
}
Apply("team", new() { Percent = 46, LeadName = "An", Team = "Mai; Linh\nMai\nAn" });
Check(Current() is { Progress: 46, LeadResearcher: "An", ResearchTeam: "Mai\nLinh" }, "Team normalization");
Apply("team", new() { Percent = 101, LeadName = "An" });
Check(Current().Progress == 46, "Progress out of range");
var revision = db.Changes.OrderByDescending(c => c.Id).First(c => c.Target.EndsWith(" · #" + robot.Id));
Apply("status", new() { NewStatus = "Đã hoàn thành" }, robot.Id, second.Id);
Check(db.Projects.All(p => p.Progress == 100 && p.IsCompletedProduct), "Bulk completion");
Apply("category", new() { NewCategory = "Tự động hóa" }, robot.Id, second.Id);
Check(db.Projects.All(p => p.Category == "Tự động hóa"), "Bulk domain change");
Apply("revision", new() { ChangeId = revision.Id }, second.Id);
Check(db.Projects.Single(p => p.Id == second.Id).Title == second.Title, "Cross-project restore");
Change("pin", robot.Id);
Change("hide", robot.Id);
Apply("revision", new() { ChangeId = revision.Id });
Check(Current() is { Progress: 46, IsCompletedProduct: false, IsHidden: true, IsPinned: true }, "Restore content without changing publication");
Check(db.Changes.Any(c => c.Operation == "Khôi phục phiên bản"), "Restore must be audited");
await controller.DuplicateProject(robot.Id);
var copy = db.ProjectDrafts.Single();
Check(copy.ProjectId == null && copy.ReadContent() is { Id: 0, Slug: "", ResearchTeam: "Mai\nLinh", IsPinned: false, ViewCount: 0 }
    && db.Projects.Count() == 2, "Duplicate must be a separate draft");
db.ChangeTracker.Clear();
Apply("schedule", new() { PublishAt = "2009-01-01T09:00" });
Check(Current().PublishUtc == null, "Accepted a past schedule");
var tomorrow = DateTime.UtcNow.AddDays(1).Date;
Apply("schedule", new() { PublishAt = tomorrow.ToString("yyyy-MM-dd") + "T09:30" });
Check(Current().PublishUtc == tomorrow.AddHours(2.5) && data.GetProjects().Count == 1, "Scheduled visibility or time zone");
Check((await List(new() { Visibility = "scheduled" })).Rows.Single().Id == robot.Id, "Scheduled filter");
Change("cancel-schedule", robot.Id);
Check(Current() is { IsHidden: true, PublishUtc: null }, "Cancel schedule must keep project hidden");
Apply("schedule", new() { PublishAt = tomorrow.ToString("yyyy-MM-dd") + "T08:00" });
var publicController = new ProjectsController(data, db) { ControllerContext = controller.ControllerContext, TempData = controller.TempData };
http.Request.Method = "GET";
Check(publicController.Detail(robot.Slug) is NotFoundResult && Current().ViewCount == 0, "Future detail exposed");
// Simulate crossing the publication time, without running a timer or writing a second status flag.
db.Projects.Where(p => p.Id == robot.Id).ExecuteUpdate(s => s.SetProperty(p => p.PublishUtc, DateTime.UtcNow.AddSeconds(-1)));
var edits = db.Changes.Count();
Check(publicController.Detail(robot.Slug) is ViewResult && Current().ViewCount == 1, "Due publication or views");
await controller.ProjectPreview(robot.Id);
Check(db.Changes.Count() == edits && Current().ViewCount == 1, "Preview and counting must not create edits");
Apply("revision", new() { ChangeId = revision.Id });
Check(Current().ViewCount == 1, "Restore overwrote analytics");
var report = (FileContentResult)await controller.ProjectReport("xlsx", new() { Q = "canh" });
using var document = SpreadsheetDocument.Open(new MemoryStream(report.FileContents), false);
var errors = new OpenXmlValidator().Validate(document).ToList();
Check(errors.Count == 0, string.Join(", ", errors.Select(e => e.Description)));
Check(document.WorkbookPart!.WorksheetParts.Single().Worksheet.Descendants<DocumentFormat.OpenXml.Spreadsheet.Row>().Count() == 2,
    "Report ignores filters");
Console.WriteLine("Project management checks passed.");

sealed class TestTempData : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
