using Microsoft.EntityFrameworkCore;
using web_robotics.Models;

namespace web_robotics.Data;

public static class MagazineContent
{
    public static IQueryable<KnowledgeArticle> Articles(RoboticsDbContext db, int issueId) =>
        from entry in db.MagazineEntries.AsNoTracking()
        join article in db.Articles.AsNoTracking() on entry.ArticleId equals article.Id
        where entry.MagazineIssueId == issueId
        orderby entry.Position, entry.ArticleId
        select article;

    public static string? EmbeddedCover(MagazineCover? cover) => cover is null
        ? null
        : $"data:{cover.ContentType};base64,{Convert.ToBase64String(cover.Bytes)}";
}
