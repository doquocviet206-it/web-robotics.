using Microsoft.EntityFrameworkCore;
using web_robotics.Models;
using web_robotics.Services;

namespace web_robotics.Data;

public static class DatabaseInitializer
{
    private const int LabContentSeedId = 2;
    private const int OiaPublicReportSeedId = 3;

    public static void Initialize(RoboticsDbContext db)
    {
        db.Database.Migrate();
        ImportOnce(db, LabContentSeedId, ImportLabContent);
        ImportOnce(db, OiaPublicReportSeedId, ImportOiaPublicReport);
    }

    private static void ImportOnce(RoboticsDbContext db, int seedId, Action<RoboticsDbContext> import)
    {
        if (db.SeedHistory.Any(x => x.Id == seedId)) return;

        using var transaction = db.Database.BeginTransaction();
        db.SeedHistory.Add(new DatabaseSeedState { Id = seedId });
        try
        {
            // Claim the seed key before writes so simultaneous startups cannot import twice.
            db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            transaction.Rollback();
            db.ChangeTracker.Clear();
            if (db.SeedHistory.Any(x => x.Id == seedId)) return;
            throw;
        }

        import(db);
        db.SaveChanges();
        transaction.Commit();
    }

    private static void ImportLabContent(RoboticsDbContext db)
    {
        var projects = LabProjectContent.GetProjects();
        var projectSlugs = db.Projects.Select(x => x.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var project in projects.Where(x => !projectSlugs.Contains(x.Slug)))
        {
            project.IsPinned = true;
            db.Projects.Add(project);
        }

        var articleSlugs = db.Articles.IgnoreQueryFilters().Select(x => x.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);
        db.Articles.AddRange(LabBlogContent.GetArticles().Where(x => !articleSlugs.Contains(x.Slug)));

        var documentUrls = db.Documents.Select(x => x.DownloadOrViewUrl).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var project in projects)
        {
            foreach (var resource in LabProjectContent.GetResources(project.Slug))
            {
                if (!documentUrls.Add(resource.Url)) continue;
                db.Documents.Add(CreateProjectDocument(project, resource));
            }
        }
    }

    private static void ImportOiaPublicReport(RoboticsDbContext db)
    {
        if (db.Documents.Any(document => document.DownloadOrViewUrl == LabProjectContent.OiaPublicReportUrl)) return;
        var project = db.Projects.AsNoTracking().SingleOrDefault(item => item.Slug == "lab-platform-oia");
        if (project == null) return;

        var resource = LabProjectContent.GetResources(project.Slug).Single(item => item.Url == LabProjectContent.OiaPublicReportUrl);
        db.Documents.Add(CreateProjectDocument(project, resource));
    }

    private static LabDocGuide CreateProjectDocument(ProjectItem project, (string Title, string Url) resource) => new()
    {
        Title = $"{resource.Title} · {project.Title}",
        Category = "Hồ sơ dự án",
        Description = project.ShortDescription,
        FileSize = Path.GetExtension(resource.Url).TrimStart('.').ToUpperInvariant(),
        DownloadOrViewUrl = resource.Url
    };
}

