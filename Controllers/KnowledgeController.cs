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
    public class KnowledgeController(RoboticsDataService data, RoboticsDbContext db) : Controller
    {
        public IActionResult Index(string? category, string? level, string? search, TimeFilter time, bool resultsOnly = false, int page = 1)
        {
            var catalog = data.GetKnowledgeArticles();
            IEnumerable<KnowledgeArticle> articles = catalog;

            if (!string.IsNullOrWhiteSpace(category) && category != "All")
            {
                articles = articles.Where(a => ContentChoices.DomainMatches(a.Category, category));
            }

            if (!string.IsNullOrWhiteSpace(level) && level != "All")
            {
                articles = articles.Where(a => a.Level.Contains(level, System.StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = ContentChoices.SearchKey(search);
                articles = articles.Where(a => ContentChoices.SearchKey(a.Title).Contains(s) ||
                    ContentChoices.SearchKey(a.Summary).Contains(s) ||
                    a.Tags.Any(tag => ContentChoices.SearchKey(tag).Contains(s)));
            }

            ViewBag.CurrentCategory = ContentChoices.Domain(category ?? "All");
            ViewBag.Categories = ContentChoices.DomainOptions(catalog.Select(a => a.Category));
            ViewBag.CurrentLevel = level ?? "All";
            ViewBag.CurrentSearch = search ?? "";

            ViewBag.Time = time;
            var results = time.Apply(articles, TimeFilter.ArticleDate);
            const int pageSize = 9;
            var pages = Math.Max(1, (int)Math.Ceiling(results.Count / (double)pageSize));
            page = Math.Clamp(page, 1, pages);
            var routes = time.Route;
            routes["category"] = (string)ViewBag.CurrentCategory;
            routes["level"] = (string)ViewBag.CurrentLevel;
            routes["search"] = search ?? "";
            string? Link(int target)
            {
                var values = new Microsoft.AspNetCore.Routing.RouteValueDictionary();
                foreach (var (key, value) in routes) values[key] = value;
                values["page"] = target;
                return Url.Action(nameof(Index), values);
            }
            ViewBag.Pagination = (page, pages, Link(page - 1), Link(page + 1));
            var pageItems = results.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return resultsOnly ? PartialView("_ArticleResults", pageItems) : View(pageItems);
        }

        public async Task<IActionResult> Detail(string id)
        {
            var article = await FindArticle(id);
            if (article == null) return NotFound();

            var related = data.GetKnowledgeArticles().Where(a => a.Id != article.Id)
                .OrderByDescending(a => a.Category == article.Category).Take(3).ToList();
            ViewBag.RelatedArticles = related;
            var comments = await db.ArticleComments.AsNoTracking()
                .Where(comment => comment.ArticleId == article.Id)
                .OrderBy(comment => comment.CreatedAtUtc)
                .ThenBy(comment => comment.Id)
                .ToListAsync(HttpContext.RequestAborted);
            ViewBag.Discussion = new Discussion("Knowledge", article.Slug, "article-comments", comments);
            ViewBag.CommentError = TempData["CommentError"];
            ViewBag.CommentSuccess = TempData["CommentSuccess"];

            return View(article);
        }

        [Authorize(Roles = AdminAccount.ContentRoles)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(string? id, string? content, int? parentCommentId)
        {
            var article = await FindArticle(id);
            if (article == null) return NotFound();
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)) return Forbid();

            var text = content?.Trim();
            if (text is not { Length: > 0 and <= 2000 })
            {
                TempData["CommentError"] = "Bình luận phải có từ 1 đến 2.000 ký tự.";
                return RedirectToComments(article.Slug);
            }

            var cancellationToken = HttpContext.RequestAborted;
            var parents = db.ArticleComments.Where(comment =>
                comment.Id == parentCommentId && comment.ArticleId == article.Id && comment.ParentCommentId == null);
            if (parentCommentId.HasValue && !await parents.AnyAsync(cancellationToken))
                return MissingParent(article.Slug);

            db.ArticleComments.Add(new ArticleComment
            {
                ArticleId = article.Id,
                ParentCommentId = parentCommentId,
                AuthorAccountId = accountId,
                AuthorName = User.Identity?.Name ?? "Thành viên",
                AuthorRole = User.IsInRole(AdminAccount.Administrator) ? AdminAccount.Administrator
                    : User.IsInRole(AdminAccount.Editor) ? AdminAccount.Editor : AdminAccount.User,
                Content = text,
                CreatedAtUtc = DateTime.UtcNow
            });
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                if (await FindArticle(article.Slug) == null) return NotFound();
                if (parentCommentId.HasValue && !await parents.AnyAsync(cancellationToken))
                    return MissingParent(article.Slug);
                throw;
            }

            TempData["CommentSuccess"] = "Đã gửi bình luận.";
            return RedirectToComments(article.Slug);
        }

        [Authorize(Roles = AdminAccount.Administrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> DeleteComment(string? id, int commentId) =>
            RemoveComment(id, commentId, withdraw: false);

        [Authorize(Roles = AdminAccount.ContentRoles)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> WithdrawComment(string? id, int commentId) =>
            RemoveComment(id, commentId, withdraw: true);

        private async Task<IActionResult> RemoveComment(string? id, int commentId, bool withdraw)
        {
            var article = await FindArticle(id);
            if (article == null) return NotFound();

            var cancellationToken = HttpContext.RequestAborted;
            var comments = db.ArticleComments.Where(comment => comment.Id == commentId && comment.ArticleId == article.Id);
            if (withdraw)
            {
                if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)) return Forbid();
                var owner = await comments.Select(comment => (int?)comment.AuthorAccountId).SingleOrDefaultAsync(cancellationToken);
                if (owner == null) return NotFound();
                if (owner != accountId) return Forbid();
                comments = comments.Where(comment => comment.AuthorAccountId == accountId);
            }

            var item = await comments.SingleOrDefaultAsync(cancellationToken);
            if (item == null) return NotFound();
            if (item.ParentCommentId == null)
                await db.ArticleComments.Where(x => x.ParentCommentId == commentId).LoadAsync(cancellationToken);
            db.ArticleComments.Remove(item);
            try { await db.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException) { return NotFound(); }
            TempData["CommentSuccess"] = withdraw ? "Đã thu hồi bình luận của bạn." : "Đã xóa bình luận.";
            return RedirectToComments(article.Slug);
        }

        private Task<KnowledgeArticle?> FindArticle(string? slug)
        {
            if (string.IsNullOrWhiteSpace(slug)) return Task.FromResult<KnowledgeArticle?>(null);

            var normalized = slug.ToUpperInvariant();
            return db.Articles.AsNoTracking()
                .OrderBy(article => article.Id)
                .FirstOrDefaultAsync(article => article.Slug.ToUpper() == normalized, HttpContext.RequestAborted);
        }

        private IActionResult MissingParent(string slug)
        {
            TempData["CommentError"] = "Không tìm thấy bình luận cần trả lời.";
            return RedirectToComments(slug);
        }

        private IActionResult RedirectToComments(string slug) =>
            RedirectToAction(nameof(Detail), null, new { id = slug }, "article-comments");
    }
}


