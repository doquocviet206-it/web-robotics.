using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

namespace web_robotics.Controllers
{
    public class ProjectsController : Controller
    {
        private readonly RoboticsDataService _data;
        private readonly RoboticsDbContext _db;
        public ProjectsController(RoboticsDataService data, RoboticsDbContext db)
        {
            _data = data;
            _db = db;
        }

        public IActionResult Index(string? category, string? status, string? search, TimeFilter time, bool resultsOnly = false, bool homeGrid = false)
        {
            var catalog = _data.GetProjects();
            var projects = ProjectSearch.Find(catalog, search, category, status);

            ViewBag.CurrentCategory = ContentChoices.Domain(category ?? "All");
            ViewBag.CurrentStatus = status ?? "All";
            ViewBag.CurrentSearch = search ?? "";
            ViewBag.Categories = ContentChoices.DomainOptions(catalog.Select(p => p.Category));
            ViewBag.CompletedCount = catalog.Count(p => p.IsCompletedProduct);

            ViewBag.Time = time;
            var results = time.Apply(projects, _ => null, p => p.Year, preserveOrder: !string.IsNullOrWhiteSpace(search));
            if (resultsOnly && homeGrid && results.Count > 0)
                ViewBag.HomeProjectGrid = new HomeProjectGrid(results, _data.GetProjectUpdatedDates());
            return resultsOnly ? PartialView("_ProjectResults", results) : View(results);
        }

        [HttpGet]
        public IActionResult Suggest(string? q, string? category, string? status)
        {
            var query = q?.Trim() ?? string.Empty;
            var suggestions = ProjectSearch.Find(_data.GetProjects(), query, category, status)
                .Take(6)
                .Select(p => new SearchSuggestion
                {
                    Title = p.Title,
                    Category = ContentChoices.Domain(p.Category),
                    Url = Url.Action(nameof(Detail), new { id = p.Slug })!,
                    Icon = "bi-cpu"
                })
                .ToList();

            return Json(suggestions);
        }

        public IActionResult Completed()
        {
            var projects = _data.GetProjects().Where(p => p.IsCompletedProduct).ToList();
            ViewBag.Title = "Sản Phẩm Đã Hoàn Thành & Chuyển Giao Công Nghệ";
            return View("Completed", projects);
        }

        public IActionResult Detail(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var project = FindProject(id);
            if (project == null)
            {
                return NotFound();
            }

            // Increment atomically without generating a content revision or changing the last edit date.
            if (HttpMethods.IsGet(Request.Method))
                _db.PublicProjects.Where(p => p.Id == project.Id)
                    .ExecuteUpdate(set => set.SetProperty(p => p.ViewCount, p => p.ViewCount + 1));

            var related = _data.GetProjects().Where(p => p.Id != project.Id).Take(3).ToList();
            ViewBag.RelatedProjects = related;
            var blogTag = LabProjectDetails.GetBlogTag(project.Slug);
            ViewBag.ProjectArticles = blogTag == null
                ? new List<KnowledgeArticle>()
                : _data.GetKnowledgeArticles().Where(article => article.Tags.Contains(blogTag, StringComparer.OrdinalIgnoreCase)).Take(4).ToList();
            ViewBag.ProjectComments = _db.ProjectComments.AsNoTracking()
                .Where(comment => comment.ProjectId == project.Id)
                .OrderBy(comment => comment.CreatedAtUtc)
                .ToList();
            ViewBag.CommentError = TempData["CommentError"];
            ViewBag.CommentSuccess = TempData["CommentSuccess"];

            return View(project);
        }

        [Authorize(Roles = AdminAccount.ContentRoles)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(string? id, string? content, int? parentCommentId)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var project = FindProject(id);
            if (project == null)
                return NotFound();

            var text = content?.Trim();
            if (text is not { Length: > 0 and <= 2000 })
            {
                TempData["CommentError"] = "Bình luận phải có từ 1 đến 2.000 ký tự.";
                return RedirectToComments(project.Slug);
            }

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
                return Forbid();

            if (parentCommentId is int parentId &&
                !await _db.ProjectComments.AsNoTracking().AnyAsync(comment =>
                    comment.Id == parentId && comment.ProjectId == project.Id && comment.ParentCommentId == null,
                    HttpContext.RequestAborted))
            {
                TempData["CommentError"] = "Không tìm thấy bình luận cần trả lời.";
                return RedirectToComments(project.Slug);
            }

            var role = User.IsInRole(AdminAccount.Administrator) ? AdminAccount.Administrator
                : User.IsInRole(AdminAccount.Editor) ? AdminAccount.Editor
                : AdminAccount.User;
            _db.ProjectComments.Add(new ProjectComment
            {
                ProjectId = project.Id,
                ParentCommentId = parentCommentId,
                AuthorAccountId = accountId,
                AuthorName = User.Identity?.Name ?? "Thành viên",
                AuthorRole = role,
                Content = text,
                CreatedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(HttpContext.RequestAborted);
            TempData["CommentSuccess"] = "Đã gửi bình luận.";

            return RedirectToComments(project.Slug);
        }

        [Authorize(Roles = AdminAccount.Administrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(string? id, int commentId)
        {
            var project = FindProject(id);
            if (project == null)
                return NotFound();

            var comment = await _db.ProjectComments.SingleOrDefaultAsync(item =>
                item.Id == commentId && item.ProjectId == project.Id, HttpContext.RequestAborted);
            if (comment == null)
                return NotFound();

            if (comment.ParentCommentId == null)
                await _db.ProjectComments.Where(x => x.ParentCommentId == commentId).LoadAsync(HttpContext.RequestAborted);
            _db.ProjectComments.Remove(comment);
            await _db.SaveChangesAsync(HttpContext.RequestAborted);
            TempData["CommentSuccess"] = "Đã xóa bình luận.";
            return RedirectToComments(project.Slug);
        }

        [Authorize(Roles = AdminAccount.ContentRoles)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WithdrawComment(string? id, int commentId)
        {
            var project = FindProject(id);
            if (project == null)
                return NotFound();

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
                return Forbid();

            var comment = await _db.ProjectComments.SingleOrDefaultAsync(item =>
                item.Id == commentId && item.ProjectId == project.Id, HttpContext.RequestAborted);
            if (comment == null)
                return NotFound();
            if (comment.AuthorAccountId != accountId)
                return Forbid();

            if (comment.ParentCommentId == null)
                await _db.ProjectComments.Where(x => x.ParentCommentId == commentId).LoadAsync(HttpContext.RequestAborted);
            _db.ProjectComments.Remove(comment);
            await _db.SaveChangesAsync(HttpContext.RequestAborted);
            TempData["CommentSuccess"] = "Đã thu hồi bình luận của bạn.";
            return RedirectToComments(project.Slug);
        }

        private ProjectItem? FindProject(string? slug)
        {
            if (string.IsNullOrWhiteSpace(slug)) return null;
            var normalized = slug.ToUpperInvariant();
            return _db.PublicProjects.AsNoTracking().FirstOrDefault(item => item.Slug.ToUpper() == normalized);
        }

        private IActionResult RedirectToComments(string slug)
        {
            var url = Url.Action(nameof(Detail), new { id = slug }) ?? "/";
            return Redirect(url + "#project-comments");
        }
    }
}


