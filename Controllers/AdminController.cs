using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

namespace web_robotics.Controllers;

[Authorize(Roles = AdminAccount.ContentRoles)]
[Route("quan-tri-noi-bo")]
public partial class AdminController(RoboticsDbContext db, ILogger<AdminController> logger, IWebHostEnvironment environment,
    ReviewListUpdates reviewUpdates, RoboticsDataService data) : Controller
{
    [Authorize(Roles = AdminAccount.Administrator)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("lich-su")]
    public async Task<IActionResult> History(string? q, string? kind, string? operation, int page = 1, long? detail = null)
    {
        var ct = HttpContext.RequestAborted;
        var all = db.Changes.AsNoTracking();
        var query = all;
        q = q?.Trim();
        if (!string.IsNullOrEmpty(q)) query = query.Where(x => x.Actor.Contains(q) || x.Target.Contains(q));
        if (!string.IsNullOrEmpty(kind)) query = query.Where(x => x.Kind == kind);
        if (!string.IsNullOrEmpty(operation)) query = query.Where(x => x.Operation == operation);

        const int size = 20;
        var total = await query.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
        page = Math.Clamp(page, 1, pages);
        var rows = await query.OrderByDescending(x => x.CreatedUtc).ThenByDescending(x => x.Id)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new HistoryRow(x.Id, x.CreatedUtc, x.Kind, x.Target, x.Actor, x.Operation))
            .ToListAsync(ct);
        var selected = detail.HasValue && rows.Any(x => x.Id == detail)
            ? await all.SingleOrDefaultAsync(x => x.Id == detail.Value, ct) : null;
        return View(new HistoryPage(rows, selected, total, page, pages, q, kind, operation,
            await all.Select(x => x.Kind).Distinct().OrderBy(x => x).ToListAsync(ct),
            await all.Select(x => x.Operation).Distinct().OrderBy(x => x).ToListAsync(ct)));
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? tab = null, string? q = null,
        string? category = null, int page = 1, int? edit = null,
        [FromQuery] ProjectFilters? filters = null, bool fragment = false)
    {
        var cancellation = HttpContext.RequestAborted;
        var query = q?.Trim() ?? "";
        category = category?.Trim() ?? "";
        if (string.IsNullOrEmpty(tab))
            tab = AdminAccess.Modules.FirstOrDefault(module => User.Allows(module.Key, ContentAccess.Read)).Key;
        if (string.IsNullOrEmpty(tab) && User.IsInRole(AdminAccount.User))
            return RedirectToAction("UserHome", "Account");
        if (string.IsNullOrEmpty(tab) || !AdminAccess.Modules.Any(module => module.Key == tab)
            || !(tab == "articles" && edit == 0
                ? User.CanWriteArticle()
                : User.Allows(tab, edit.HasValue ? ContentAccess.Edit : ContentAccess.Read)))
            return Forbid();

        object? editor = null;
        if (edit == 0)
        {
            editor = tab switch
            {
                "articles" => await NewArticleAsync(cancellation),
                "publications" => new ResearchPublication { Year = DateTime.Today.Year },
                "documents" => new LabDocGuide { Version = "v1.0" },
                _ => new ProjectItem { Year = DateTime.Today.Year, Status = "Đang nghiên cứu" }
            };
        }
        else if (edit.HasValue)
        {
            editor = tab switch
            {
                "articles" => await db.Articles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == edit, cancellation),
                "publications" => await db.Publications.AsNoTracking().FirstOrDefaultAsync(x => x.Id == edit, cancellation),
                "documents" => await db.Documents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == edit, cancellation),
                _ => await db.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == edit && x.DeletedUtc == null, cancellation)
            };
            if (editor == null)
                TempData["Error"] = "Nội dung này không còn tồn tại.";
        }

        if (editor is ProjectItem { Id: > 0 } liveProject)
        {
            var draftId = await db.ProjectDrafts.Where(x => x.ProjectId == liveProject.Id)
                .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(cancellation);
            if (draftId.HasValue) return RedirectToAction(nameof(ReviewProject), new { id = draftId.Value });
        }
        if (editor != null)
        {
            return View(new AdminIndexModel
            {
                Tab = tab, Query = query, Category = category, Page = Math.Max(1, page), Editor = editor,
                ProjectFilters = editor is ProjectItem ? filters : null,
                DraftId = editor is ProjectItem ? Guid.NewGuid() : Guid.Empty
            });
        }

        if (tab == "projects")
            return await ProjectList(filters ?? new ProjectFilters { Q = query, Category = category, Page = page }, fragment);

        IQueryable<AdminRow> source = tab switch
        {
            "articles" => db.Articles.AsNoTracking().Select(x => new AdminRow { Id = x.Id, Title = x.Title, Category = x.Category, Detail = x.Level, Slug = x.Slug, Year = null }),
            "publications" => db.Publications.AsNoTracking().Select(x => new AdminRow { Id = x.Id, Title = x.Title, Category = x.Category, Detail = x.Authors, Year = x.Year }),
            "documents" => db.Documents.AsNoTracking().Select(x => new AdminRow { Id = x.Id, Title = x.Title, Category = x.Category, Detail = x.Version, Year = null }),
            _ => throw new InvalidOperationException("Unknown content module.")
        };

        var storedCategories = await source.Select(x => x.Category).Where(x => x != "").Distinct()
            .OrderBy(x => x).ToListAsync(cancellation);
        var contentDomains = tab == "articles";
        var categories = contentDomains ? ContentChoices.DomainOptions(storedCategories) : storedCategories;
        if (category.Length > 0)
        {
            if (contentDomains)
            {
                var matches = storedCategories.Where(value => ContentChoices.DomainMatches(value, category)).ToArray();
                source = source.Where(x => matches.Contains(x.Category));
                category = ContentChoices.Domain(category);
            }
            else source = source.Where(x => x.Category == category);
        }
        if (query.Length > 0)
        {
            var search = query.ToLowerInvariant();
            source = source.Where(x => x.Title.Contains(query) || x.Detail.Contains(query)
                || x.Title.ToLower().Contains(search) || x.Detail.ToLower().Contains(search));
        }

        var total = await source.CountAsync(cancellation);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)AdminIndexModel.PageSize)));
        var sorted = tab == "publications" ? source.OrderByDescending(x => x.Year).ThenByDescending(x => x.Id)
            : source.OrderByDescending(x => x.Id);

        var model = new AdminIndexModel
        {
            Tab = tab, Query = query, Category = category, Page = page, Total = total,
            Categories = categories,
            Rows = await sorted.Skip((page - 1) * AdminIndexModel.PageSize).Take(AdminIndexModel.PageSize)
                .ToListAsync(cancellation)
        };

        return View(model);
    }

    private IActionResult BackToList(string tab) =>
        RedirectToAction(nameof(Index), new
        {
            tab, q = Request.Form["q"].ToString(), category = Request.Form["filterCategory"].ToString(),
            page = Request.Form["page"].ToString()
        });

    private IActionResult EditorError(string tab, object editor, string message)
    {
        TempData["Error"] = message;
        return View(nameof(Index), new AdminIndexModel
        {
            Tab = tab, Editor = editor,
            DraftId = Guid.TryParse(Request.Form["draftId"], out var draftId) ? draftId : Guid.Empty,
            DraftRevision = int.TryParse(Request.Form["draftRevision"], out var revision) ? revision : 0,
            Query = Request.Form["q"].ToString(),
            Category = Request.Form["filterCategory"].ToString(),
            Page = int.TryParse(Request.Form["page"], out var page) ? Math.Max(1, page) : 1
        });
    }

    private IActionResult SaveEditor(string tab, object editor, Action? onFailure = null)
    {
        try
        {
            db.SaveChanges();
            if (tab == "articles") reviewUpdates.ArticlesChanged();
            if (editor is KnowledgeArticle { ReviewStatus: ArticleReviewStatus.Pending })
                return RedirectToAction("UserHome", "Account");
            return BackToList(tab);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning("Could not save admin content in {Tab}: {ErrorType}", tab, exception.GetType().Name);
            onFailure?.Invoke();
            TempData.Remove("Success");
            return EditorError(tab, editor, "Không thể lưu nội dung. Hãy kiểm tra dữ liệu và thử lại.");
        }
    }

    [HttpPost("DeleteSelected")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteSelected(string tab, int[] ids)
    {
        if (!AdminAccess.Modules.Any(module => module.Key == tab) ||
            !User.Allows(tab, ContentAccess.Manage)) return Forbid();

        if (!ModelState.IsValid || ids.Length == 0 || ids.Length > AdminIndexModel.PageSize || ids.Any(id => id <= 0))
        {
            TempData["Error"] = "Hãy chọn các mục cần xóa trên trang hiện tại.";
            return BackToList(tab);
        }

        if (tab == "projects") return ChangeProjects(ids, "trash", LegacyProjectFilters());
        var deleted = 0;
        var skipped = 0;
        var uploads = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in ids.Distinct())
        {
            // Resolve each identifier within the authorized module, just like single-item deletion.
            if (!User.Allows(tab, ContentAccess.Manage)) return Forbid();
            object? item = tab switch
            {
                "articles" => db.Articles.Find(id),
                "publications" => db.Publications.Find(id),
                "documents" => db.Documents.Find(id),
                _ => null
            };
            if (item == null || !TryDeleteContent(tab, item, uploads)) skipped++;
            else deleted++;
        }

        CompleteDeletion(tab, deleted, uploads);
        if (deleted > 0) TempData["Success"] = $"Đã xóa {deleted} mục.";
        if (skipped > 0) TempData["Error"] = $"Không xóa được {skipped} mục. Mục có thể đã bị xóa hoặc đang được sử dụng.";
        return BackToList(tab);
    }

    private IActionResult DeleteItem(string tab, object? item, string? title)
    {
        if (item == null) TempData["Error"] = "Nội dung này không còn tồn tại.";
        else
        {
            var uploads = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (TryDeleteContent(tab, item, uploads))
            {
                CompleteDeletion(tab, 1, uploads);
                TempData["Success"] = $"Đã xóa \"{title}\".";
            }
            else TempData["Error"] = "Không thể xóa nội dung. Hãy thử lại.";
        }
        return BackToList(tab);
    }

    private bool TryDeleteContent(string tab, object item, HashSet<string> uploads)
    {
        try
        {
            var candidateUrls = CollectUploadUrls(item);
            if (item is KnowledgeArticle article)
            {
                db.ArticleComments.Where(x => x.ArticleId == article.Id).Load();
                db.MagazineEntries.Where(x => x.ArticleId == article.Id).Load();
            }
            db.Remove(item);
            db.SaveChanges();
            uploads.UnionWith(candidateUrls);
            return true;
        }
        catch (DbUpdateException exception)
        {
            db.ChangeTracker.Clear();
            logger.LogWarning("Could not delete admin content in {Tab}: {ErrorType}", tab, exception.GetType().Name);
            return false;
        }
    }

    private void CompleteDeletion(string tab, int deleted, HashSet<string> uploads)
    {
        if (deleted == 0) return;
        if (tab == "articles") reviewUpdates.ArticlesChanged();
        try
        {
            DeleteUnusedUploads(uploads);
        }
        catch (System.Data.Common.DbException exception)
        {
            logger.LogWarning("Content was deleted but upload cleanup failed in {Tab}: {ErrorType}", tab, exception.GetType().Name);
        }
    }

    private static HashSet<string> CollectUploadUrls(object item)
    {
        var urls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void AddFromText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                         text, @"/uploads/(?:posts|projects)/[A-Za-z0-9._-]+"))
            {
                urls.Add(m.Value);
            }
        }

        switch (item)
        {
            case ProjectItem p:
                AddFromText(p.ImageUrl);
                AddFromText(p.DetailedDescription);
                AddFromText(p.RelatedDocumentUrl);
                break;
            case ProjectDraft d:
                AddFromText(d.Content);
                break;
            case KnowledgeArticle a:
                AddFromText(a.ContentMarkdown);
                AddFromText(a.CoverImageUrl);
                AddFromText(a.RelatedDocumentUrl);
                break;
        }
        return urls;
    }

    private void DeleteUnusedUploads(HashSet<string> candidateUrls)
    {
        if (candidateUrls.Count == 0) return;

        var stillReferenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in db.Projects.AsNoTracking().Select(x => new { x.ImageUrl, x.DetailedDescription, x.RelatedDocumentUrl }))
        {
            foreach (var u in candidateUrls)
            {
                if (p.ImageUrl.Contains(u, StringComparison.OrdinalIgnoreCase) ||
                    p.DetailedDescription.Contains(u, StringComparison.OrdinalIgnoreCase) ||
                    p.RelatedDocumentUrl?.Contains(u, StringComparison.OrdinalIgnoreCase) == true)
                    stillReferenced.Add(u);
            }
        }
        foreach (var dContent in db.ProjectDrafts.AsNoTracking().Select(x => x.Content))
        {
            foreach (var u in candidateUrls)
            {
                if (dContent.Contains(u, StringComparison.OrdinalIgnoreCase))
                    stillReferenced.Add(u);
            }
        }
        foreach (var a in db.Articles.IgnoreQueryFilters().AsNoTracking().Select(x => new { x.ContentMarkdown, x.CoverImageUrl, x.RelatedDocumentUrl }))
        {
            foreach (var u in candidateUrls)
            {
                if (a.ContentMarkdown.Contains(u, StringComparison.OrdinalIgnoreCase) ||
                    a.CoverImageUrl?.Contains(u, StringComparison.OrdinalIgnoreCase) == true ||
                    a.RelatedDocumentUrl?.Contains(u, StringComparison.OrdinalIgnoreCase) == true)
                    stillReferenced.Add(u);
            }
        }

        var uploadsRoot = Path.GetFullPath(Path.Combine(environment.WebRootPath, "uploads"));
        foreach (var url in candidateUrls)
        {
            if (stillReferenced.Contains(url)) continue;
            var relative = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(environment.WebRootPath, relative));
            if (!fullPath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                continue;
            DeleteIncompleteImage(fullPath);
        }
    }

    [HttpGet("du-an/cho-duyet")]
    [RequireContentAccess("projects", ContentAccess.Edit)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ProjectReviews(int page = 1, string? q = null, string? category = null, bool fragment = false)
    {
        q = q?.Trim() ?? "";
        category = category is "new" or "update" ? category : "";
        var drafts = ActiveProjectDrafts.AsNoTracking();
        if (q.Length > 0)
        {
            var search = q.ToLowerInvariant();
            drafts = drafts.Where(x => x.Title.ToLower().Contains(search));
        }
        if (category == "new") drafts = drafts.Where(x => x.ProjectId == null);
        if (category == "update") drafts = drafts.Where(x => x.ProjectId != null);

        var count = await drafts.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(count / (double)AdminIndexModel.PageSize));
        page = Math.Clamp(page, 1, pages);
        var rows = await drafts.OrderByDescending(x => x.UpdatedUtc).ThenBy(x => x.Id)
            .Skip((page - 1) * AdminIndexModel.PageSize).Take(AdminIndexModel.PageSize)
            .Select(x => new ProjectReviewRow(x.Id, x.Title, x.ProjectId != null, x.Revision)).ToListAsync();
        var model = new ProjectReviewList(rows, page, pages, count, q, category);
        return fragment ? PartialView("_ProjectReviewRows", model) : View(model);
    }

    [HttpGet("du-an/cho-duyet/updates")]
    [RequireContentAccess("projects", ContentAccess.Edit)]
    public Task ProjectReviewUpdates() => StreamReviewUpdates(reviewUpdates.WatchProjects);

    [HttpGet("bai-viet/cho-duyet/updates")]
    [Authorize(Roles = AdminAccount.Administrator)]
    public Task ArticleReviewUpdates() => StreamReviewUpdates(reviewUpdates.WatchArticles);

    private async Task StreamReviewUpdates(Func<Task> watch)
    {
        var cancellation = HttpContext.RequestAborted;
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpResponseBodyFeature>()?.DisableBuffering();
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                var next = watch();
                await Response.WriteAsync("data: refresh\n\n", cancellation);
                await Response.Body.FlushAsync(cancellation);
                await Task.WhenAny(next, Task.Delay(TimeSpan.FromSeconds(30), cancellation));
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // The browser closed the stream.
        }
    }

    [HttpGet("du-an/cho-duyet/{id:guid}")]
    [RequireContentAccess("projects", ContentAccess.Edit)]
    public async Task<IActionResult> ReviewProject(Guid id, string? q = null, string? category = null, int page = 1)
    {
        var draft = await ActiveProjectDrafts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (draft == null) return NotFound();
        var content = draft.ReadContent();
        if (draft.ProjectId is int projectId)
        {
            var version = await db.Projects.Where(p => p.Id == projectId).Select(p => p.ContentVersion).SingleAsync();
            if (version != content.ContentVersion)
            {
                TempData["Error"] = "Dự án đã thay đổi sau khi lưu bản nháp. Hãy kiểm tra lại nội dung và phân công trước khi xuất bản.";
                content.ContentVersion = version;
            }
        }
        return View(nameof(Index), new AdminIndexModel
        {
            Tab = "projects", Editor = content, DraftId = id, DraftRevision = draft.Revision,
            Query = q ?? "", Category = category ?? "", Page = Math.Max(1, page)
        });
    }

    [HttpPost("SaveProject")]
    [RequireContentAccess("projects", ContentAccess.Edit)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> SaveProject(ProjectItem model, string? keyFeaturesText, IFormFile? imageFile,
        Guid draftId, int draftRevision, bool publish = false, string? categoryOther = null,
        string[]? selectedFeatures = null, string? featureOther = null, string? authorJobTitleOther = null,
        string? publishAt = null)
    {
        if (publish && !User.Allows("projects", ContentAccess.Manage)) return Forbid();
        if (draftId == Guid.Empty || draftRevision < 0 || (publish && draftRevision == 0)) return BadRequest();
        var draft = await db.ProjectDrafts.FindAsync(draftId);
        if ((draft?.Revision ?? 0) != draftRevision || (draft != null && (draft.ProjectId ?? 0) != model.Id))
            return DraftConflict();
        if (draft == null && model.Id != 0 && await db.ProjectDrafts.AnyAsync(x => x.ProjectId == model.Id))
            return DraftConflict();
        var features = (selectedFeatures ?? []).Concat(SplitLines(keyFeaturesText)).Concat(SplitLines(featureOther)).ToList();
        model.KeyFeatures = features.Select(ContentChoices.Clean).Where(value => value.Length > 0)
            .Select(value => ContentChoices.Features.FirstOrDefault(option =>
                ContentChoices.SearchKey(option) == ContentChoices.SearchKey(value)) ?? value)
            .DistinctBy(ContentChoices.SearchKey).ToList();
        var validCategory = TryContentDomain(model.Category, categoryOther, out var category);
        model.Category = category;
        model.Status ??= string.Empty;
        model.ShortDescription ??= string.Empty;
        model.DetailedDescription ??= string.Empty;
        model.TechStack ??= string.Empty;
        model.Specifications ??= string.Empty;
        model.LeadResearcher ??= string.Empty;
        model.ImageUrl ??= string.Empty;
        model.ImageCaption ??= string.Empty;
        if (ModelState[nameof(model.Id)]?.Errors.Count > 0 || model.Id < 0)
            return BadRequest();

        if (string.IsNullOrWhiteSpace(model.Title))
        {
            return EditorError("projects", model, "Tên dự án không được để trống.");
        }

        var savedDraft = draft?.ReadContent();
        var validMetadata = TryAuthorMetadata(model.AuthorJobTitle, authorJobTitleOther, model.AuthorOrganization,
            model.RelatedDocumentUrl, null, out var metadata);
        model.AuthorJobTitle = metadata.JobTitle;
        model.AuthorOrganization = metadata.Organization;
        model.RelatedDocumentUrl = metadata.DocumentUrl;
        if (!validMetadata)
            return EditorError("projects", model, "Kiểm tra chức vụ, đơn vị và đường dẫn tài liệu.");

        if (!validCategory)
            return EditorError("projects", model, "Chọn lĩnh vực hoặc nhập lĩnh vực khác tối đa 191 ký tự.");
        if (model.KeyFeatures.Count > 50 || features.Any(value => value.Length > 120 || value.Any(char.IsControl)))
            return EditorError("projects", model, "Chọn tối đa 50 tính năng, mỗi tên tối đa 120 ký tự.");

        if (string.IsNullOrWhiteSpace(model.LeadResearcher) ||
            string.IsNullOrWhiteSpace(model.TechStack))
        {
            return EditorError("projects", model, "Hãy điền lĩnh vực, chủ nhiệm đề tài và công nghệ sử dụng.");
        }

        if (ModelState[nameof(model.Year)]?.Errors.Count > 0)
            return EditorError("projects", model, "Hãy nhập giá trị số hợp lệ.");

        model.Title = model.Title.Trim();
        model.Category = model.Category.Trim();
        model.LeadResearcher = model.LeadResearcher.Trim();
        model.TechStack = model.TechStack.Trim();

        var existing = model.Id == 0 ? null : await db.Projects.FindAsync(model.Id);
        var previous = savedDraft ?? existing;
        var savedSlug = existing?.Slug ?? savedDraft?.Slug;
        model.Slug = string.IsNullOrWhiteSpace(savedSlug) ? Slugify(model.Title) : savedSlug;
        if (model.Id == 0 && model.Slug.Length > 191) model.Slug = model.Slug[..191].TrimEnd('-');
        if (model.ContentVersion != (existing?.ContentVersion ?? 0)) return DraftConflict();
        if (!Request.Form.ContainsKey("ResearchTeam")) model.ResearchTeam ??= previous?.ResearchTeam;
        if (model.Status is not (ProjectWorkflow.Active or ProjectWorkflow.Completed) ||
            ModelState[nameof(model.Progress)]?.Errors.Count > 0 || model.Progress is < 0 or > 100)
            return EditorError("projects", model, "Kiểm tra trạng thái và tiến độ từ 0 đến 100%.");
        if (!ProjectWorkflow.TryTeam(model.LeadResearcher, model.ResearchTeam, out var team))
            return EditorError("projects", model, "Kiểm tra chủ nhiệm và danh sách thành viên nghiên cứu.");
        model.ResearchTeam = team;
        ProjectWorkflow.SetStatus(model, model.Status);
        DateTime? schedule = null;
        if (publish && !string.IsNullOrWhiteSpace(publishAt))
        {
            if (!ProjectWorkflow.TrySchedule(publishAt, out var utc))
                return EditorError("projects", model, "Chọn thời gian công khai trong tương lai theo giờ Việt Nam.");
            schedule = utc;
        }
        if (string.IsNullOrWhiteSpace(model.ImageUrl))
        {
            model.ImageUrl = "https://images.unsplash.com/photo-1485827404703-89b55fcc595e?auto=format&fit=crop&w=800&q=80";
        }

        if (model.Slug.Length == 0)
            return EditorError("projects", model, "Tên dự án hoặc tiêu đề cần có ít nhất một chữ cái hoặc chữ số.");

        model.AuthorJobTitle ??= Request.Form.ContainsKey(nameof(model.AuthorJobTitle)) ? null : previous?.AuthorJobTitle;
        model.AuthorOrganization ??= Request.Form.ContainsKey(nameof(model.AuthorOrganization)) ? null : previous?.AuthorOrganization;
        model.RelatedDocumentUrl ??= Request.Form.ContainsKey(nameof(model.RelatedDocumentUrl)) ? null : previous?.RelatedDocumentUrl;
        if (model.Id != 0 && (existing == null || existing.DeletedUtc != null))
            return EditorError("projects", model, "Không tìm thấy dự án cần cập nhật.");

        if (model.Id == 0 && await db.Projects.AnyAsync(x => x.Slug == model.Slug))
        {
            model.Slug = $"{model.Slug[..Math.Min(model.Slug.Length, 182)]}-{Guid.NewGuid().ToString("N")[..8]}";
        }

        string? uploadedPath = null;
        var previousUrl = model.ImageUrl;
        if (imageFile != null)
        {
            if (imageFile.Length is < 12 or > 5 * 1024 * 1024)
                return EditorError("projects", model, "Chọn tệp hợp lệ có dung lượng tối đa 5 MB.");

            try
            {
                await using var input = imageFile.OpenReadStream();
                var header = new byte[12];
                var cancellation = HttpContext.RequestAborted;
                await input.ReadExactlyAsync(header, cancellation);
                var extension = GetUploadExtension(header, input);
                if (extension == null)
                    return EditorError("projects", model, "Chọn tệp JPG, PNG, WebP, PDF hoặc DOCX.");

                var directory = Path.Combine(environment.WebRootPath, "uploads", "projects");
                Directory.CreateDirectory(directory);
                var fileName = $"{Guid.NewGuid():N}{extension}";
                uploadedPath = Path.Combine(directory, fileName);
                await using var output = new FileStream(uploadedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await output.WriteAsync(header, cancellation);
                await input.CopyToAsync(output, cancellation);
                model.ImageUrl = $"/uploads/projects/{fileName}";
            }
            catch (OperationCanceledException)
            {
                DeleteIncompleteImage(uploadedPath);
                throw;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                DeleteIncompleteImage(uploadedPath);
                logger.LogWarning("Could not write an uploaded project image: {ErrorType}", exception.GetType().Name);
                return EditorError("projects", model, "Không thể tải tệp lên. Hãy chọn lại tệp và thử lại.");
            }
        }

        if (publish)
        {
            if (existing == null)
            {
                model.PublishUtc = schedule;
                db.Projects.Add(model);
            }
            else ApplyProjectContent(existing, model, schedule);
            db.ProjectDrafts.Remove(draft!);
        }
        else
        {
            if (draft == null)
            {
                draft = new ProjectDraft { Id = draftId, ProjectId = existing?.Id };
                db.ProjectDrafts.Add(draft);
            }
            draft.SaveContent(model);
        }
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            DeleteIncompleteImage(uploadedPath);
            return DraftConflict();
        }
        catch (DbUpdateException exception)
        {
            DeleteIncompleteImage(uploadedPath);
            model.ImageUrl = previousUrl;
            logger.LogWarning("Could not save project draft {Id}: {ErrorType}", draftId, exception.GetType().Name);
            return EditorError("projects", model, "Không thể lưu. Hãy mở lại bản nháp mới nhất trước khi thử lại.");
        }
        reviewUpdates.ProjectsChanged();
        TempData["Success"] = !publish ? "Đã lưu bản nháp. Bạn có thể tiếp tục chỉnh sửa và xem trước."
            : model.IsScheduled ? "Đã lên lịch công khai dự án."
            : model.IsHidden ? "Đã cập nhật dự án đang ẩn." : $"Đã xuất bản “{model.Title}”.";
        var reviewFilters = new
        {
            q = Request.Form["q"].ToString(),
            category = Request.Form["filterCategory"].ToString(),
            page = Request.Form["page"].ToString()
        };
        return publish
            ? RedirectToAction(nameof(ProjectReviews), reviewFilters)
            : RedirectToAction(nameof(ReviewProject), new { id = draftId, reviewFilters.q, reviewFilters.category, reviewFilters.page });
    }

    private IActionResult DraftConflict()
    {
        TempData["Error"] = "Bản nháp đã thay đổi hoặc đã được xuất bản. Hãy mở lại phiên bản mới nhất.";
        return RedirectToAction(nameof(ProjectReviews));
    }

    private static string? GetUploadExtension(ReadOnlySpan<byte> header, Stream input)
    {
        if (header.StartsWith(new byte[] { 0xff, 0xd8, 0xff })) return ".jpg";
        if (header.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a })) return ".png";
        if (header.StartsWith("RIFF"u8) && header[8..].SequenceEqual("WEBP"u8)) return ".webp";
        if (header.StartsWith("%PDF-"u8)) return ".pdf";
        if (header.StartsWith(new byte[] { 0x50, 0x4b, 0x03, 0x04 }))
        {
            try
            {
                input.Position = 0;
                using var archive = new System.IO.Compression.ZipArchive(input, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: true);
                if (archive.GetEntry("[Content_Types].xml") != null &&
                    archive.GetEntry("word/document.xml") != null &&
                    archive.GetEntry("word/vbaProject.bin") == null)
                    return ".docx";
            }
            catch (InvalidDataException)
            {
                return null;
            }
            finally
            {
                input.Position = header.Length;
            }
        }

        return null;
    }

    private void DeleteIncompleteImage(string? path)
    {
        if (path == null) return;
        try
        {
            System.IO.File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Could not remove an incomplete project image: {ErrorType}", exception.GetType().Name);
        }
    }

    [HttpPost("DeleteProject")]
    [RequireContentAccess("projects", ContentAccess.Manage)]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteProject(int id) => ChangeProjects([id], "trash", LegacyProjectFilters());

    [HttpPost("SaveArticle")]
    [ValidateAntiForgeryToken]
    public IActionResult SaveArticle(KnowledgeArticle model, string? tagsText, string? categoryOther,
        string? authorJobTitleOther)
    {
        if (!(model.Id == 0 ? User.CanWriteArticle() : User.Allows("articles", ContentAccess.Edit)))
            return Forbid();

        var hasSlug = Request.Form.ContainsKey(nameof(model.Slug));
        var hasReadTime = Request.Form.ContainsKey(nameof(model.ReadTimeMinutes));
        model.Tags = SplitComma(tagsText);
        var validCategory = TryContentDomain(model.Category, categoryOther, out var category);
        model.Category = category;
        model.Level ??= string.Empty;
        model.Author ??= string.Empty;
        model.PublishedDate ??= string.Empty;
        model.Summary ??= string.Empty;
        model.ContentMarkdown ??= string.Empty;
        if (ModelState[nameof(model.Id)]?.Errors.Count > 0 || model.Id < 0)
            return BadRequest();
        var submittedByUser = User.IsInRole(AdminAccount.User);
        if (submittedByUser && string.IsNullOrWhiteSpace(model.ContentMarkdown))
            return EditorError("articles", model, "Hãy nhập nội dung bài viết trước khi gửi duyệt.");

        var validMetadata = TryAuthorMetadata(model.AuthorJobTitle, authorJobTitleOther, model.AuthorOrganization,
            model.RelatedDocumentUrl, model.CoverImageUrl, out var metadata);
        model.AuthorJobTitle = metadata.JobTitle;
        model.AuthorOrganization = metadata.Organization;
        model.RelatedDocumentUrl = metadata.DocumentUrl;
        model.CoverImageUrl = metadata.CoverUrl;
        if (!validMetadata)
            return EditorError("articles", model, "Kiểm tra chức vụ, đơn vị, đường dẫn ảnh bìa và tài liệu.");

        if (!validCategory)
            return EditorError("articles", model, "Chọn lĩnh vực hoặc nhập lĩnh vực khác tối đa 191 ký tự.");

        if (string.IsNullOrWhiteSpace(model.Title))
        {
            return EditorError("articles", model, "Tiêu đề bài viết không được để trống.");
        }

        if (ModelState[nameof(model.ReadTimeMinutes)]?.Errors.Count > 0)
            return EditorError("articles", model, "Hãy nhập giá trị số hợp lệ.");

        model.Title = model.Title.Trim();

        var allArticles = db.Articles.IgnoreQueryFilters();
        if (!hasSlug && model.Id > 0)
            model.Slug = allArticles.Where(x => x.Id == model.Id).Select(x => x.Slug).FirstOrDefault() ?? "";
        model.Slug = string.IsNullOrWhiteSpace(model.Slug) ? Slugify(model.Title) : model.Slug.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(model.PublishedDate))
        {
            model.PublishedDate = DateTime.Now.ToString("dd/MM/yyyy");
        }
        if (model.ReadTimeMinutes <= 0) model.ReadTimeMinutes = 5;

        if (model.Slug.Length == 0)
            return EditorError("articles", model, "Tên dự án hoặc tiêu đề cần có ít nhất một chữ cái hoặc chữ số.");
        if (model.Id != 0 && allArticles.Any(x => x.Slug == model.Slug && x.Id != model.Id))
            return EditorError("articles", model, "Đường dẫn bài viết đã được sử dụng.");

        if (model.Id == 0)
        {
            if (allArticles.Any(x => x.Slug == model.Slug))
            {
                model.Slug = $"{model.Slug}-{Guid.NewGuid().ToString("N")[..8]}";
            }
            model.ReviewStatus = ArticleReviewStatus.Published;
            model.SubmittedById = null;
            if (submittedByUser)
            {
                if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var userId))
                    return Forbid();
                model.ReviewStatus = ArticleReviewStatus.Pending;
                model.SubmittedById = userId;
                model.PublishedDate = string.Empty;
            }

            db.Articles.Add(model);
            TempData["Success"] = submittedByUser
                ? $"Đã gửi bài viết \"{model.Title}\" để Admin kiểm duyệt."
                : $"Đã thêm bài viết \"{model.Title}\".";
        }
        else
        {
            var existing = db.Articles.FirstOrDefault(x => x.Id == model.Id);
            if (existing == null)
            {
                return EditorError("articles", model, "Không tìm thấy bài viết cần cập nhật.");
            }

            existing.Title = model.Title;
            existing.Slug = model.Slug;
            existing.Category = model.Category;
            existing.Level = model.Level;
            existing.Author = model.Author;
            if (Request.Form.ContainsKey(nameof(model.AuthorJobTitle))) existing.AuthorJobTitle = model.AuthorJobTitle;
            if (Request.Form.ContainsKey(nameof(model.AuthorOrganization))) existing.AuthorOrganization = model.AuthorOrganization;
            if (Request.Form.ContainsKey(nameof(model.RelatedDocumentUrl))) existing.RelatedDocumentUrl = model.RelatedDocumentUrl;
            if (Request.Form.ContainsKey(nameof(model.CoverImageUrl))) existing.CoverImageUrl = model.CoverImageUrl;
            existing.PublishedDate = model.PublishedDate;
            if (hasReadTime) existing.ReadTimeMinutes = model.ReadTimeMinutes;
            existing.Summary = model.Summary;
            existing.ContentMarkdown = model.ContentMarkdown;
            existing.Tags = model.Tags;
            TempData["Success"] = $"Đã cập nhật bài viết \"{model.Title}\".";
        }

        return SaveEditor("articles", model);
    }

    [Authorize(Roles = AdminAccount.Administrator)]
    [HttpGet("bai-viet/cho-duyet")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ArticleReviews(int page = 1, bool fragment = false)
    {
        var cancellation = HttpContext.RequestAborted;
        var pending = db.Articles.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.ReviewStatus == ArticleReviewStatus.Pending);
        var total = await pending.CountAsync(cancellation);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)AdminIndexModel.PageSize));
        page = Math.Clamp(page, 1, pages);
        var rows = await pending.OrderByDescending(x => x.Id)
            .Skip((page - 1) * AdminIndexModel.PageSize).Take(AdminIndexModel.PageSize)
            .Select(x => new ArticleReviewRow(x.Id, x.Title, x.Author, x.Category, x.Slug, x.ReviewStatus))
            .ToListAsync(cancellation);
        var model = new ArticleReviewList(rows, page, pages, total);
        return fragment ? PartialView("_ArticleReviewRows", model) : View(model);
    }

    [Authorize(Roles = AdminAccount.Administrator)]
    [HttpGet("bai-viet/cho-duyet/{id:int}")]
    public async Task<IActionResult> ReviewArticle(int id)
    {
        var article = await db.Articles.IgnoreQueryFilters().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.ReviewStatus == ArticleReviewStatus.Pending, HttpContext.RequestAborted);
        return article == null ? NotFound() : View(article);
    }

    [Authorize(Roles = AdminAccount.Administrator)]
    [HttpPost("bai-viet/cho-duyet/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideArticleReview(int id, bool? approve)
    {
        if (approve == null) return BadRequest();

        var status = approve.Value ? ArticleReviewStatus.Published : ArticleReviewStatus.Rejected;
        var date = approve.Value ? DateTime.Today.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture) : "";
        var article = await db.Articles.IgnoreQueryFilters().SingleOrDefaultAsync(
            x => x.Id == id && x.ReviewStatus == ArticleReviewStatus.Pending, HttpContext.RequestAborted);
        var changed = 0;
        if (article != null)
        {
            article.ReviewStatus = status;
            article.PublishedDate = date;
            try { changed = await db.SaveChangesAsync(HttpContext.RequestAborted); }
            catch (DbUpdateConcurrencyException) { /* Another reviewer decided first. */ }
        }

        if (changed == 0)
            TempData["Error"] = "Bài viết này đã được xử lý hoặc không còn tồn tại.";
        else
        {
            reviewUpdates.ArticlesChanged();
            TempData["Success"] = approve.Value ? "Đã duyệt và xuất bản bài viết." : "Đã từ chối bài viết.";
        }

        return RedirectToAction(nameof(ArticleReviews));
    }

    [HttpPost("DeleteArticle")]
    [RequireContentAccess("articles", ContentAccess.Manage)]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteArticle(int id)
    {
        var item = db.Articles.FirstOrDefault(x => x.Id == id);
        return DeleteItem("articles", item, item?.Title);
    }

    [HttpPost("SavePublication")]
    [RequireContentAccess("publications", ContentAccess.Edit)]
    [ValidateAntiForgeryToken]
    public IActionResult SavePublication(ResearchPublication model)
    {
        model.Authors ??= string.Empty;
        model.JournalOrConference ??= string.Empty;
        model.Doi ??= string.Empty;
        model.Abstract ??= string.Empty;
        model.PaperUrl ??= string.Empty;
        model.CitationRank ??= string.Empty;
        model.Category ??= string.Empty;
        if (ModelState[nameof(model.Id)]?.Errors.Count > 0 || model.Id < 0)
            return BadRequest();

        if (string.IsNullOrWhiteSpace(model.Title))
        {
            return EditorError("publications", model, "Tiêu đề công bố không được để trống.");
        }

        if (ModelState[nameof(model.Year)]?.Errors.Count > 0)
            return EditorError("publications", model, "Hãy nhập giá trị số hợp lệ.");

        model.Title = model.Title.Trim();

        if (model.Year <= 0) model.Year = DateTime.Now.Year;

        if (model.Id == 0)
        {
            db.Publications.Add(model);
            TempData["Success"] = $"Đã thêm công bố \"{model.Title}\".";
        }
        else
        {
            var existing = db.Publications.FirstOrDefault(x => x.Id == model.Id);
            if (existing == null)
            {
                return EditorError("publications", model, "Không tìm thấy công bố cần cập nhật.");
            }

            existing.Title = model.Title;
            existing.Authors = model.Authors;
            existing.JournalOrConference = model.JournalOrConference;
            existing.Year = model.Year;
            existing.Doi = model.Doi;
            existing.Abstract = model.Abstract;
            existing.PaperUrl = model.PaperUrl;
            existing.CitationRank = model.CitationRank;
            existing.Category = model.Category;
            TempData["Success"] = $"Đã cập nhật công bố \"{model.Title}\".";
        }

        return SaveEditor("publications", model);
    }

    [HttpPost("DeletePublication")]
    [RequireContentAccess("publications", ContentAccess.Manage)]
    [ValidateAntiForgeryToken]
    public IActionResult DeletePublication(int id)
    {
        var item = db.Publications.Find(id);
        return DeleteItem("publications", item, item?.Title);
    }

    [HttpPost("SaveDocument")]
    [RequireContentAccess("documents", ContentAccess.Edit)]
    [ValidateAntiForgeryToken]
    public IActionResult SaveDocument(LabDocGuide model)
    {
        model.Category ??= string.Empty;
        model.FileSize ??= string.Empty;
        model.Version ??= string.Empty;
        model.Description ??= string.Empty;
        model.TargetAudience ??= string.Empty;
        model.DownloadOrViewUrl ??= string.Empty;
        if (ModelState[nameof(model.Id)]?.Errors.Count > 0 || model.Id < 0)
            return BadRequest();

        if (string.IsNullOrWhiteSpace(model.Title))
        {
            return EditorError("documents", model, "Tên tài liệu không được để trống.");
        }

        model.Title = model.Title.Trim();

        if (model.Id == 0)
        {
            db.Documents.Add(model);
            TempData["Success"] = $"Đã thêm tài liệu \"{model.Title}\".";
        }
        else
        {
            var existing = db.Documents.FirstOrDefault(x => x.Id == model.Id);
            if (existing == null)
            {
                return EditorError("documents", model, "Không tìm thấy tài liệu cần cập nhật.");
            }

            existing.Title = model.Title;
            existing.Category = model.Category;
            existing.FileSize = model.FileSize;
            existing.Version = model.Version;
            existing.Description = model.Description;
            existing.TargetAudience = model.TargetAudience;
            existing.DownloadOrViewUrl = model.DownloadOrViewUrl;
            TempData["Success"] = $"Đã cập nhật tài liệu \"{model.Title}\".";
        }

        return SaveEditor("documents", model);
    }

    [HttpPost("DeleteDocument")]
    [RequireContentAccess("documents", ContentAccess.Manage)]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteDocument(int id)
    {
        var item = db.Documents.Find(id);
        return DeleteItem("documents", item, item?.Title);
    }

    [HttpPost("tai-anh")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadImages(List<IFormFile> files)
    {
        if (!User.Allows("projects", ContentAccess.Edit) && !User.CanWriteArticle())
            return Forbid();

        if (files == null || files.Count == 0)
            return BadRequest(new { error = "Chưa chọn ảnh nào." });

        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var uploadDir = Path.Combine(environment.WebRootPath, "uploads", "posts");
        Directory.CreateDirectory(uploadDir);

        var urls = new List<string>();
        foreach (var file in files.Take(20))
        {
            if (file.Length <= 0 || file.Length > 5 * 1024 * 1024) continue;
            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrEmpty(ext) || !allowed.Contains(ext)) continue;

            var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            var fullPath = Path.Combine(uploadDir, fileName);
            await using var stream = System.IO.File.Create(fullPath);
            await file.CopyToAsync(stream, HttpContext.RequestAborted);
            urls.Add($"/uploads/posts/{fileName}");
        }

        if (urls.Count == 0)
            return BadRequest(new { error = "Chỉ hỗ trợ ảnh JPG, PNG, WebP, GIF tối đa 5 MB mỗi ảnh." });

        return Json(new { urls });
    }

    [HttpPost("xem-truoc-noi-dung")]
    [ValidateAntiForgeryToken]
    public IActionResult RenderPreviewBody([FromQuery] bool project, [FromForm] string? body)
    {
        if (project ? !User.Allows("projects", ContentAccess.Edit)
            : !User.CanWriteArticle() && !User.Allows("articles", ContentAccess.Edit))
            return Forbid();

        return Content(MarkdownContentHelper.RenderWithImages(body, includeImageContent: project), "text/html");
    }

    [HttpPost("nhap-word")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportWord(IFormFile? file)
    {
        if (!User.Allows("projects", ContentAccess.Edit) && !User.CanWriteArticle())
            return Forbid();

        if (file == null || file.Length <= 0)
            return BadRequest(new { error = "Vui lòng chọn một tệp Word (.docx)." });

        if (file.Length > 15 * 1024 * 1024)
            return BadRequest(new { error = "Tệp Word không được vượt quá 15 MB." });

        if (!string.Equals(Path.GetExtension(file.FileName), ".docx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Chỉ hỗ trợ định dạng tệp Word .docx." });

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await web_robotics.Services.WordImportService.ParseDocxAsync(
                stream, environment.WebRootPath, HttpContext.RequestAborted);
            return Json(result);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không thể đọc tệp Word .docx");
            return BadRequest(new { error = "Không thể đọc nội dung tệp Word này. Hãy kiểm tra lại định dạng .docx." });
        }
    }

    private async Task<KnowledgeArticle> NewArticleAsync(CancellationToken ct)
    {
        var article = new KnowledgeArticle
        {
            Author = User.Identity?.Name ?? "",
            ReadTimeMinutes = 5,
            PublishedDate = User.IsInRole(AdminAccount.User) ? "" : DateTime.UtcNow.AddHours(7).ToString("dd/MM/yyyy")
        };
        if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id))
            return article;
        var profile = await (from account in db.Set<AdminAccount>()
                             join userProfile in db.Set<UserProfile>() on account.Id equals userProfile.AccountId into profiles
                             from userProfile in profiles.DefaultIfEmpty()
                             where account.Id == id
                             select new { account.JobTitle, userProfile.DisplayName, userProfile.Organization })
            .SingleOrDefaultAsync(ct);
        if (profile != null)
        {
            if (!string.IsNullOrWhiteSpace(profile.DisplayName)) article.Author = profile.DisplayName;
            article.AuthorJobTitle = profile.JobTitle;
            article.AuthorOrganization = profile.Organization;
        }
        return article;
    }

    private static bool TryAuthorMetadata(string? selectedJob, string? customJob, string? organization,
        string? document, string? cover, out (string? JobTitle, string? Organization, string? DocumentUrl, string? CoverUrl) result)
    {
        var validJob = ContentChoices.TryChoice(selectedJob, customJob, 100, false, out var job);
        var org = ContentChoices.Clean(organization);
        var documentUrl = document?.Trim();
        var coverUrl = cover?.Trim();
        result = (Optional(job), Optional(org), Optional(documentUrl), Optional(coverUrl));
        return validJob && org.Length <= 200 && organization?.Any(char.IsControl) != true &&
            ValidUrl(result.DocumentUrl) && ValidUrl(result.CoverUrl);

        static string? Optional(string? value) => string.IsNullOrEmpty(value) ? null : value;
        static bool ValidUrl(string? url) => url == null ||
            url.Length <= 2048 && !url.Any(char.IsWhiteSpace) && MarkdownContentHelper.IsSafeUrl(url);
    }

    private bool TryContentDomain(string? selected, string? custom, out string value)
    {
        if (!ContentChoices.TryChoice(selected, custom, 191, true, out value) ||
            ContentChoices.SearchKey(value) == "all")
            return false;

        var canonical = ContentChoices.Domain(value);
        var key = ContentChoices.SearchKey(canonical);
        value = ContentChoices.Domains.FirstOrDefault(domain => ContentChoices.SearchKey(domain) == key)
            ?? data.GetContentDomains().FirstOrDefault(domain => ContentChoices.SearchKey(domain) == key)
            ?? canonical;
        return true;
    }

    private static List<string> SplitLines(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? new List<string>()
            : text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static List<string> SplitComma(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? new List<string>()
            : text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static string Slugify(string input)
    {
        var chars = input.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var raw = new string(chars);
        while (raw.Contains("--")) raw = raw.Replace("--", "-");
        return raw.Trim('-');
    }
}
