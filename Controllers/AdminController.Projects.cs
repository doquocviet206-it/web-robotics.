using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

namespace web_robotics.Controllers;

public partial class AdminController
{
    private IQueryable<ProjectDraft> ActiveProjectDrafts => db.ProjectDrafts.Where(d =>
        d.ProjectId == null || db.Projects.Any(p => p.Id == d.ProjectId && p.DeletedUtc == null));

    private IQueryable<ProjectItem> ProjectRecords(bool inTrash) => inTrash
        ? db.Projects.Where(p => p.DeletedUtc != null)
        : db.Projects.Where(p => p.DeletedUtc == null);

    private async Task<IActionResult> ProjectList(ProjectFilters filter, bool fragment)
    {
        if (filter.Trash && !User.Allows("projects", ContentAccess.Manage)) return Forbid();
        var model = await QueryProjects(filter);
        return fragment ? PartialView("_ProjectRows", model) : View("ProjectManager", model);
    }

    private async Task<ProjectManagement> QueryProjects(ProjectFilters filter, bool allPages = false)
    {
        var ct = HttpContext.RequestAborted;
        // Only list metadata is needed for accent-insensitive search. Load full content on demand.
        var items = await ProjectRecords(filter.Trash).AsNoTracking()
            .Select(p => new ProjectItem {
                Id = p.Id, Title = p.Title, Year = p.Year, Category = p.Category, Status = p.Status,
                LeadResearcher = p.LeadResearcher, ImageUrl = p.ImageUrl, IsHidden = p.IsHidden,
                IsPinned = p.IsPinned, DeletedUtc = p.DeletedUtc, PublishUtc = p.PublishUtc,
                Progress = p.Progress, ViewCount = p.ViewCount, ResearchTeam = p.ResearchTeam,
                ContentVersion = p.ContentVersion
            }).ToListAsync(ct);
        var comparer = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("vi-VN"), true);
        string[] Options(Func<ProjectItem, string> value, string? selected = null) => items.Select(value).Append(selected ?? "")
            .Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().Order(comparer).ToArray();
        foreach (var item in items) item.Category = ContentChoices.Domain(item.Category);
        filter.Q = filter.Q?.Trim();
        if (!string.IsNullOrEmpty(filter.Category)) filter.Category = ContentChoices.Domain(filter.Category);
        var terms = ContentChoices.SearchKey(filter.Q).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var matches = items.Where(p =>
            (string.IsNullOrEmpty(filter.Category) || p.Category == filter.Category) &&
            (string.IsNullOrEmpty(filter.Status) || p.Status == filter.Status) &&
            (string.IsNullOrEmpty(filter.Lead) || p.LeadResearcher == filter.Lead) &&
            (filter.Year == null || p.Year == filter.Year) &&
            filter.Visibility switch {
                "hidden" => p.IsHidden, "public" => !p.IsHidden && !p.IsScheduled,
                "scheduled" => p.IsScheduled, "pinned" => p.IsPinned, _ => true
            });
        if (terms.Length > 0)
            matches = matches.Where(p => {
                var text = ContentChoices.SearchKey($"{p.Title} {p.Category} {p.LeadResearcher} {p.ResearchTeam} {p.Status} {p.Year}");
                return terms.All(term => text.Contains(term, StringComparison.Ordinal));
            });
        var found = matches.ToList();
        ct.ThrowIfCancellationRequested();
        var updates = found.Count == 0 || !allPages && filter.Trash && filter.Sort is not ("updated" or "-updated")
            ? new Dictionary<int, DateTime>() : data.GetProjectUpdatedDates();
        var sorted = filter.Sort switch
        {
            "name" => found.OrderBy(p => p.Title, comparer),
            "-name" => found.OrderByDescending(p => p.Title, comparer),
            "year" => found.OrderBy(p => p.Year),
            "-year" => found.OrderByDescending(p => p.Year),
            "views" => found.OrderBy(p => p.ViewCount),
            "-views" => found.OrderByDescending(p => p.ViewCount),
            "progress" => found.OrderBy(p => p.Progress),
            "-progress" => found.OrderByDescending(p => p.Progress),
            "updated" => found.OrderBy(p => !updates.ContainsKey(p.Id)).ThenBy(p => updates.GetValueOrDefault(p.Id)),
            "-updated" => found.OrderByDescending(p => updates.GetValueOrDefault(p.Id)),
            "status" => found.OrderBy(p => p.Status, comparer),
            "-status" => found.OrderByDescending(p => p.Status, comparer),
            _ => found.OrderByDescending(p => p.DeletedUtc)
        };
        const int size = AdminIndexModel.PageSize;
        var pages = Math.Max(1, (found.Count + size - 1) / size);
        filter.Page = Math.Clamp(filter.Page, 1, pages);
        var ordered = sorted.ThenByDescending(p => p.Id);
        var rows = allPages ? ordered.ToList() : ordered.Skip((filter.Page - 1) * size).Take(size).ToList();
        return new ProjectManagement(filter, rows, Options(p => p.Category), Options(p => p.Status, filter.Status),
            items.Select(p => p.Year).Distinct().OrderDescending().ToArray(), Options(p => p.LeadResearcher, filter.Lead),
            updates, found.Count, pages, filter.Trash ? await ProjectRecords(false).CountAsync(ct) : items.Count);
    }

    [HttpGet("du-an/{id:int}/xem-nhanh")]
    [RequireContentAccess("projects", ContentAccess.Read)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ProjectPreview(int id)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, HttpContext.RequestAborted);
        if (project == null || project.DeletedUtc.HasValue && !User.Allows("projects", ContentAccess.Manage))
            return NotFound();
        return PartialView("_ProjectPreview", project);
    }

    private ProjectFilters LegacyProjectFilters() => new()
    {
        Q = Request.Form["q"], Category = Request.Form["filterCategory"],
        Page = int.TryParse(Request.Form["page"], out var page) ? page : 1
    };

    [HttpPost("du-an/cap-nhat")]
    [RequireContentAccess("projects", ContentAccess.Manage)]
    [ValidateAntiForgeryToken]
    public IActionResult ProjectAction([FromForm] int[] ids, [FromForm] string operation,
        [FromQuery] ProjectFilters filter, [FromForm] ProjectChange? change = null) => ChangeProjects(ids, operation, filter, change);

    private IActionResult ChangeProjects(int[] ids, string operation, ProjectFilters filter, ProjectChange? change = null)
    {
        if (!User.Allows("projects", ContentAccess.Manage)) return Forbid();
        if (!ModelState.IsValid || ids.Length is 0 or > AdminIndexModel.PageSize || ids.Any(id => id <= 0) ||
            operation is not ("pin" or "unpin" or "hide" or "show" or "trash" or "restore" or "status" or "category"
                or "team" or "schedule" or "cancel-schedule" or "revision")) return BadRequest();
        if (operation is "team" or "schedule" or "cancel-schedule" or "revision" && ids.Length != 1) return BadRequest();
        var restore = operation == "restore";
        var items = ProjectRecords(restore).Where(p => ids.Contains(p.Id)).ToList();
        if (items.Count != ids.Distinct().Count() || (operation == "pin" && items.Any(p => p.IsHidden)) ||
            (change?.ExpectedVersion is int version && items.Any(p => p.ContentVersion != version)))
        {
            TempData["Error"] = "Danh sách đã thay đổi. Hãy kiểm tra lại dự án.";
            return RedirectToAction(nameof(Index), filter.Route());
        }
        change ??= new();
        var category = "";
        if (operation == "category" && !TryContentDomain(change.NewCategory, null, out category))
            return InvalidProjectChange(filter, "Chọn lĩnh vực hợp lệ.");
        if (operation == "status" && change.NewStatus is not (ProjectWorkflow.Active or ProjectWorkflow.Completed))
            return InvalidProjectChange(filter, "Chọn trạng thái dự án.");
        var now = DateTime.UtcNow;
        foreach (var p in items)
        {
            switch (operation)
            {
                case "pin": p.IsPinned = true; break;
                case "unpin": p.IsPinned = false; break;
                case "hide": case "cancel-schedule": p.IsHidden = true; p.PublishUtc = null; break;
                case "show": p.IsHidden = false; p.PublishUtc = null; break;
                case "trash": p.DeletedUtc = now; break;
                case "restore": p.DeletedUtc = null; break;
                case "status":
                    ProjectWorkflow.SetStatus(p, change.NewStatus!);
                    break;
                case "category":
                    p.Category = category;
                    break;
                case "team":
                    if (change.Percent is not (>= 0 and <= 100) ||
                        !ProjectWorkflow.TryTeam(change.LeadName, change.Team, out var team))
                        return InvalidProjectChange(filter, "Kiểm tra tiến độ, chủ nhiệm và danh sách thành viên.");
                    p.Progress = change.Percent.Value;
                    ProjectWorkflow.SetStatus(p, p.Progress == 100 ? ProjectWorkflow.Completed : ProjectWorkflow.Active);
                    p.LeadResearcher = change.LeadName!.Trim();
                    p.ResearchTeam = team;
                    break;
                case "schedule":
                    if (!ProjectWorkflow.TrySchedule(change.PublishAt, out var utc))
                        return InvalidProjectChange(filter, "Chọn thời gian công khai trong tương lai theo giờ Việt Nam.");
                    p.PublishUtc = utc;
                    p.IsHidden = false;
                    break;
                case "revision":
                    if (!RestoreContent(p, change))
                        return InvalidProjectChange(filter, "Không tìm thấy phiên bản hợp lệ của dự án.");
                    break;
            }
            if (operation is "team" or "category" or "status" && db.Entry(p).State == EntityState.Modified)
                p.ContentVersion++;
        }
        try
        {
            db.SaveChanges();
            if (operation is "trash" or "restore") reviewUpdates.ProjectsChanged();
            if (operation == "status" && Request.Headers["X-Project-Inline"] == "1") return NoContent();
            TempData["Success"] = operation switch
            {
                "pin" => "Đã ghim dự án trên trang chủ.", "unpin" => "Đã bỏ ghim dự án.",
                "hide" => "Đã ẩn dự án khỏi website.", "show" => "Đã công khai dự án.",
                "trash" => "Đã chuyển dự án vào thùng rác.", "restore" => "Đã khôi phục dự án.",
                "schedule" => "Đã lên lịch công khai dự án.", "cancel-schedule" => "Đã hủy lịch và giữ dự án ở trạng thái ẩn.",
                "revision" => "Đã khôi phục phiên bản dự án.", _ => "Đã cập nhật dự án."
            };
        }
        catch (DbUpdateException error)
        {
            logger.LogWarning("Project update failed: {ErrorType}", error.GetType().Name);
            TempData["Error"] = "Không thể cập nhật dự án. Hãy tải lại và thử lại.";
        }
        return RedirectToAction(nameof(Index), filter.Route());
    }
}
