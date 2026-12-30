using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;
using web_robotics.Models;

namespace web_robotics.Controllers;

[Authorize(Roles = AdminAccount.Administrator + "," + AdminAccount.Editor)]
[Route("quan-tri-noi-bo/tap-chi")]
[AutoValidateAntiforgeryToken]
public sealed class AdminMagazinesController(RoboticsDbContext db) : Controller
{
    [HttpGet("")]
    [RequireContentAccess("articles", ContentAccess.Edit)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await db.MagazineIssues.AsNoTracking().OrderByDescending(x => x.ReleaseDate)
            .ThenByDescending(x => x.Id).ToListAsync(cancellationToken));

    [HttpGet("bien-tap/{id:int?}")]
    [RequireContentAccess("articles", ContentAccess.Edit)]
    public async Task<IActionResult> Edit([FromRoute] int? id, CancellationToken cancellationToken)
    {
        var input = new MagazineEdit { Editor = User.Identity?.Name ?? "" };
        if (id.HasValue)
        {
            var issue = await db.MagazineIssues.AsNoTracking().Include(x => x.Entries)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (issue is null) return NotFound();
            input = new MagazineEdit
            {
                Id = issue.Id, Version = issue.Version, Name = issue.Name, Number = issue.Number,
                Topic = issue.Topic, Editor = issue.Editor, Introduction = issue.Introduction,
                ReleaseDate = issue.ReleaseDate, IsPublished = issue.IsPublished,
                ArticleIds = issue.Entries.OrderBy(x => x.Position).Select(x => x.ArticleId).ToList()
            };
        }
        return await Editor(input, cancellationToken);
    }

    [HttpPost("bien-tap/{id:int?}")]
    [RequireContentAccess("articles", ContentAccess.Edit)]
    [RequestSizeLimit(7 * 1024 * 1024)]
    public async Task<IActionResult> Edit([FromRoute] int? id, MagazineEdit input, string? intent, CancellationToken cancellationToken)
    {
        if ((id ?? 0) != input.Id) return BadRequest();
        var issue = id.HasValue
            ? await db.MagazineIssues.Include(x => x.Entries).Include(x => x.Cover)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            : new MagazineIssue();
        if (issue is null) return NotFound();

        input.IsPublished = issue.IsPublished;
        if ((issue.IsPublished || intent is "publish" or "draft")
            && !User.Allows("articles", ContentAccess.PublishArticles)) return Forbid();
        if (id.HasValue && issue.Version != input.Version)
            return Conflict("Số tạp chí đã được cập nhật. Hãy mở lại trang biên tập trước khi lưu.");

        var isPublished = intent == "publish" || (issue.IsPublished && intent != "draft");
        var articleIds = input.ArticleIds;
        var approvedCount = await db.Articles.CountAsync(x => articleIds.Contains(x.Id), cancellationToken);
        if (approvedCount != articleIds.Count)
            ModelState.AddModelError(nameof(input.ArticleIds), "Hãy chọn các bài đã được phê duyệt, mỗi bài một lần.");
        if (isPublished && articleIds.Count == 0)
            ModelState.AddModelError(nameof(input.ArticleIds), "Cần ít nhất một bài viết để xuất bản.");

        byte[]? coverBytes = null;
        string? contentType = null;
        if (input.Cover is { } upload)
        {
            if (upload.Length is > 0 and <= 5 * 1024 * 1024)
            {
                using var stream = new MemoryStream();
                await upload.CopyToAsync(stream, cancellationToken);
                coverBytes = stream.ToArray();
                contentType = DetectImageType(coverBytes);
            }
            if (contentType is null)
                ModelState.AddModelError(nameof(input.Cover), "Chọn ảnh JPEG, PNG hoặc WebP tối đa 5 MB.");
        }
        if (isPublished && contentType is null && (issue.Cover is null || input.RemoveCover))
            ModelState.AddModelError(nameof(input.Cover), "Cần ảnh bìa để xuất bản.");
        if (!ModelState.IsValid) return await Editor(input, cancellationToken);

        issue.Name = input.Name.Trim();
        issue.Number = input.Number;
        issue.Topic = input.Topic.Trim();
        issue.Editor = input.Editor.Trim();
        issue.Introduction = input.Introduction.Trim();
        issue.ReleaseDate = input.ReleaseDate!.Value;
        issue.IsPublished = isPublished;
        issue.Version = Guid.NewGuid();

        if (contentType is not null)
        {
            issue.Cover ??= new MagazineCover();
            issue.Cover.ContentType = contentType;
            issue.Cover.Bytes = coverBytes!;
        }
        else if (input.RemoveCover)
        {
            issue.Cover = null;
        }

        var existing = issue.Entries.ToDictionary(x => x.ArticleId);
        issue.Entries.RemoveAll(x => !articleIds.Contains(x.ArticleId));
        for (var position = 0; position < articleIds.Count; position++)
        {
            var articleId = articleIds[position];
            if (existing.TryGetValue(articleId, out var entry))
                entry.Position = position;
            else
                issue.Entries.Add(new MagazineEntry { ArticleId = articleId, Position = position });
        }

        if (!id.HasValue) db.MagazineIssues.Add(issue);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Số tạp chí đã được cập nhật. Hãy mở lại trang biên tập trước khi lưu.");
        }
        Response.Headers.Location = intent == "preview"
            ? Url.Action(nameof(Preview), new { id = issue.Id })
            : Url.Action(nameof(Index), new { id = (int?)null });
        return StatusCode(StatusCodes.Status303SeeOther);
    }

    [HttpGet("{id:int}/xem-truoc")]
    [RequireContentAccess("articles", ContentAccess.Edit)]
    public async Task<IActionResult> Preview([FromRoute] int id, CancellationToken cancellationToken)
    {
        var issue = await db.MagazineIssues.AsNoTracking().Include(x => x.Cover)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (issue is null) return NotFound();
        var articles = await MagazineContent.Articles(db, id).ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return View("~/Views/Magazines/Read.cshtml", new MagazineReading(issue, articles,
            MagazineContent.EmbeddedCover(issue.Cover), IsPreview: true));
    }

    [HttpGet("{id:int}/bia")]
    [RequireContentAccess("articles", ContentAccess.Edit)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Cover([FromRoute] int id, CancellationToken cancellationToken)
    {
        var cover = await db.MagazineCovers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MagazineIssueId == id, cancellationToken);
        return cover is null ? NotFound() : File(cover.Bytes, cover.ContentType);
    }

    private async Task<IActionResult> Editor(MagazineEdit input, CancellationToken cancellationToken)
    {
        input.HasCover = input.Id > 0 && await db.MagazineCovers.AnyAsync(x => x.MagazineIssueId == input.Id, cancellationToken);
        input.Choices = await db.Articles.AsNoTracking().OrderBy(x => x.Title)
            .Select(x => new MagazineArticleChoice(x.Id, x.Title, x.Category)).ToListAsync(cancellationToken);
        return View("Edit", input);
    }

    private static string? DetectImageType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff })) return "image/jpeg";
        if (bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a })) return "image/png";
        if (bytes.Length >= 12 && bytes.StartsWith("RIFF"u8) && bytes[8..].StartsWith("WEBP"u8)) return "image/webp";
        return null;
    }
}
