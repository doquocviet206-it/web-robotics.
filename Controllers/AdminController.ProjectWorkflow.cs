using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

namespace web_robotics.Controllers;

public partial class AdminController
{
    private IActionResult InvalidProjectChange(ProjectFilters filter, string message)
    {
        TempData["Error"] = message;
        return RedirectToAction(nameof(Index), filter.Route());
    }

    // A content revision must not restore a former URL, publication policy or traffic counter.
    private void ApplyProjectContent(ProjectItem current, ProjectItem content, DateTime? schedule = null)
    {
        content.Id = current.Id;
        content.Slug = current.Slug;
        content.IsPinned = current.IsPinned;
        content.IsHidden = schedule == null && current.IsHidden;
        content.PublishUtc = schedule ?? current.PublishUtc;
        content.DeletedUtc = current.DeletedUtc;
        content.ViewCount = current.ViewCount;
        content.ContentVersion = current.ContentVersion + 1;
        db.Entry(current).CurrentValues.SetValues(content);
    }

    [HttpPost("du-an/{id:int}/nhan-ban")]
    [RequireContentAccess("projects", ContentAccess.Edit)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DuplicateProject(int id)
    {
        var copy = await ProjectRecords(false).AsNoTracking().SingleOrDefaultAsync(p => p.Id == id);
        if (copy == null) return NotFound();
        copy.Id = copy.ContentVersion = 0;
        copy.Slug = "";
        copy.Title = "Bản sao – " + copy.Title;
        copy.IsHidden = copy.IsPinned = false;
        copy.ViewCount = 0;
        copy.PublishUtc = null;
        var draft = new ProjectDraft { Id = Guid.NewGuid() };
        draft.SaveContent(copy);
        db.ProjectDrafts.Add(draft);
        await db.SaveChangesAsync(HttpContext.RequestAborted);
        reviewUpdates.ProjectsChanged();
        TempData["Success"] = "Đã tạo bản sao trong danh sách chờ duyệt.";
        return RedirectToAction(nameof(ReviewProject), new { id = draft.Id });
    }

    private IQueryable<ContentChange> ProjectHistory(int id)
    {
        var suffix = " · #" + id;
        return db.Changes.AsNoTracking().Where(c => c.Kind == "Dự án" && c.Target.EndsWith(suffix));
    }

    [HttpGet("du-an/{id:int}/quan-ly")]
    [RequireContentAccess("projects", ContentAccess.Manage)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ProjectTools(int id, string mode, [FromQuery] ProjectFilters filter, int historyPage = 1)
    {
        if (mode is not ("history" or "team" or "schedule")) return BadRequest();
        var ct = HttpContext.RequestAborted;
        var project = await ProjectRecords(false).AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        if (project == null) return NotFound();
        string[] names = [];
        List<ContentChange> history = [];
        const int size = 10;
        historyPage = Math.Clamp(historyPage, 1, int.MaxValue / size);
        if (mode == "team")
        {
            names = await db.Members.AsNoTracking().Select(m => m.Name).Where(n => n != "")
                .Union(db.Projects.Where(p => p.DeletedUtc == null && p.LeadResearcher != "").Select(p => p.LeadResearcher))
                .OrderBy(n => n).ToArrayAsync(ct);
        }
        if (mode == "history")
        {
            history = await ProjectHistory(id).OrderByDescending(c => c.Id)
                .Skip((historyPage - 1) * size).Take(size + 1).ToListAsync(ct);
        }
        return PartialView("_ProjectTools", new ProjectPanel(project, filter, mode, names,
            history.Take(size).ToList(), historyPage, history.Count > size));
    }

    private bool RestoreContent(ProjectItem current, ProjectChange change)
    {
        var record = ProjectHistory(current.Id).SingleOrDefault(c => c.Id == change.ChangeId);
        var json = change.Before ? record?.BeforeJson : record?.AfterJson;
        if (string.IsNullOrEmpty(json)) return false;
        try
        {
            var content = JsonSerializer.Deserialize<ProjectItem>(json);
            if (content == null || content.Id != current.Id || string.IsNullOrWhiteSpace(content.Title) ||
                content.Progress is < 0 or > 100 || content.KeyFeatures == null) return false;
            ProjectWorkflow.SetStatus(content, content.Status);
            ApplyProjectContent(current, content);
            current.RestoringVersion = true;
            return true;
        }
        catch (JsonException) { return false; }
    }

    [HttpGet("du-an/bao-cao/{format}")]
    [RequireContentAccess("projects", ContentAccess.Read)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ProjectReport(string format, [FromQuery] ProjectFilters filter)
    {
        if (filter.Trash && !User.Allows("projects", ContentAccess.Manage)) return Forbid();
        if (format is not ("xlsx" or "pdf")) return BadRequest();
        var model = await QueryProjects(filter, allPages: true);
        var filename = $"du-an-{DateTime.UtcNow.AddHours(7):yyyyMMdd}.{format}";
        if (format == "xlsx")
            return File(ProjectReports.Excel(model), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename);
        try
        {
            var configuration = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
            var bytes = await ProjectReports.Pdf(model, configuration, HttpContext.RequestAborted);
            return File(bytes, "application/pdf", filename);
        }
        catch (Microsoft.Playwright.PlaywrightException ex)
        {
            logger.LogWarning(ex, "Project PDF export failed");
            return InvalidProjectChange(filter, "Chưa thể tạo PDF. Vui lòng kiểm tra trình duyệt trên máy chủ.");
        }
    }
}
