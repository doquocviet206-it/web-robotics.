using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;
using web_robotics.Models;

namespace web_robotics.Services;

public class RoboticsDataService(RoboticsDbContext db)
{
    private static readonly Dictionary<int, string> ExampleProjects = Snapshots(RoboticsMockData.GetProjects(), x => x.Id);
    private static readonly Dictionary<int, string> ExampleArticles = Snapshots(RoboticsMockData.GetKnowledgeArticles(), x => x.Id);
    private static readonly Dictionary<int, string> ExamplePublications = Snapshots(RoboticsMockData.GetPublications(), x => x.Id);
    private static readonly Dictionary<int, string> ExampleDocuments = Snapshots(RoboticsMockData.GetLabDocs(), x => x.Id);

    public List<string> GetContentDomains() => ContentChoices.DomainOptions(GetStoredContentDomains());

    public IEnumerable<string> GetStoredContentDomains() =>
        db.PublicProjects.Select(item => item.Category).Distinct().AsEnumerable()
            .Concat(db.Articles.Select(item => item.Category).Distinct().AsEnumerable());

    public List<ProjectItem> GetProjects() => db.PublicProjects.AsNoTracking().OrderBy(x => x.Id).AsEnumerable()
        .Where(x => !IsExample(x)).ToList();

    public List<ResearchPublication> GetPublications() => db.Publications.AsNoTracking().OrderByDescending(x => x.Year).ThenBy(x => x.Id)
        .AsEnumerable().Where(x => !MatchesExample(ExamplePublications, x.Id, x)).ToList();

    public List<KnowledgeArticle> GetKnowledgeArticles() => db.Articles.AsNoTracking().AsEnumerable()
        .OrderByDescending(TimeFilter.ArticleDate).ThenByDescending(x => x.Id).ToList();

    public List<LabDocGuide> GetLabDocs() => db.Documents.AsNoTracking().OrderBy(x => x.Id).AsEnumerable()
        .Where(x => !MatchesExample(ExampleDocuments, x.Id, x)).ToList();

    public static bool IsExample(ProjectItem item) => MatchesExample(ExampleProjects, item.Id, item);
    public static bool IsExample(KnowledgeArticle item) => MatchesExample(ExampleArticles, item.Id, item);

    public List<MagazineIssue> GetLatestIssues() => db.MagazineIssues.AsNoTracking().Where(issue => issue.IsPublished)
        .OrderByDescending(issue => issue.ReleaseDate).ThenByDescending(issue => issue.Id).Take(3).ToList();

    public List<MagazineIssue> GetPublishedIssues() => db.MagazineIssues.AsNoTracking()
        .Where(issue => issue.IsPublished).Include(issue => issue.Entries)
        .OrderByDescending(issue => issue.ReleaseDate).ThenByDescending(issue => issue.Id).ToList();

    public int GetMemberCount() => db.Members.Count();

    public LabOverviewViewModel GetLabOverview()
    {
        var projects = GetProjects();
        var publications = GetPublications();
        var articles = GetKnowledgeArticles();
        return new LabOverviewViewModel
        {
            TotalProjects = projects.Count,
            CompletedProducts = projects.Count(x => x.IsCompletedProduct),
            ActivePublications = publications.Count,
            Projects = projects.OrderByDescending(p => p.Year).ToList(),
            RecentPublications = publications.Take(3).ToList(),
            ArticleCount = articles.Count,
            MemberCount = GetMemberCount(),
            LatestArticles = articles.Take(3).ToList(),
            LatestIssues = GetLatestIssues(),
            ProjectUpdatedDates = GetProjectUpdatedDates()
        };
    }

    public Dictionary<int, DateTime> GetProjectUpdatedDates()
    {
        var updates = db.Changes.AsNoTracking().Where(change => change.Kind == "Dự án" && change.AfterJson != null)
            .GroupBy(change => change.Target)
            .Select(group => new { Target = group.Key, UpdatedUtc = group.Max(change => change.CreatedUtc) })
            .ToList();
        var dates = new Dictionary<int, DateTime>();
        foreach (var update in updates)
        {
            var marker = update.Target.LastIndexOf('#');
            if (marker < 0 || !int.TryParse(update.Target.AsSpan(marker + 1), out var id)) continue;
            if (!dates.TryGetValue(id, out var previous) || update.UpdatedUtc > previous)
                dates[id] = update.UpdatedUtc;
        }
        return dates;
    }

    // Keep records edited in the CMS visible, even if they started as example content.
    private static Dictionary<int, string> Snapshots<T>(IEnumerable<T> items, Func<T, int> id) =>
        items.ToDictionary(id, item => JsonSerializer.Serialize(item));

    private static bool MatchesExample<T>(Dictionary<int, string> examples, int id, T item) =>
        examples.TryGetValue(id, out var original) && original == JsonSerializer.Serialize(item);
}

