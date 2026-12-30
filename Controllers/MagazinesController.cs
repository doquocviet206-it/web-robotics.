using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

namespace web_robotics.Controllers;

[Route("tap-chi")]
public sealed class MagazinesController(RoboticsDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await Published.OrderByDescending(x => x.ReleaseDate).ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Read(int id, CancellationToken cancellationToken)
    {
        var issue = await Published.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (issue is null) return NotFound();
        var articles = await MagazineContent.Articles(db, id).ToListAsync(cancellationToken);
        return View(new MagazineReading(issue, articles, Url.Action(nameof(Cover), new { id, v = issue.Version })));
    }

    [HttpGet("{id:int}/bia")]
    public async Task<IActionResult> Cover(int id, CancellationToken cancellationToken)
    {
        var cover = await Published.Where(x => x.Id == id).Select(x => x.Cover)
            .SingleOrDefaultAsync(cancellationToken);
        return cover is null ? NotFound() : File(cover.Bytes, cover.ContentType);
    }

    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> Pdf(int id, [FromServices] MagazinePdf pdf, CancellationToken cancellationToken)
    {
        var issue = await Published.Include(x => x.Cover).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (issue is null) return NotFound();
        var articles = await MagazineContent.Articles(db, id).ToListAsync(cancellationToken);
        try
        {
            var bytes = await pdf.Export(ControllerContext,
                new MagazineReading(issue, articles, MagazineContent.EmbeddedCover(issue.Cover)), cancellationToken);
            return File(bytes, "application/pdf", $"tap-chi-{issue.Id}-so-{issue.Number}.pdf");
        }
        catch (PlaywrightException ex)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<MagazinesController>>()
                .LogWarning(ex, "Magazine PDF export failed for issue {IssueId}", id);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Hiện chưa thể tạo PDF. Vui lòng thử lại sau.");
        }
    }

    private IQueryable<MagazineIssue> Published => db.MagazineIssues.AsNoTracking().Where(x => x.IsPublished);
}
