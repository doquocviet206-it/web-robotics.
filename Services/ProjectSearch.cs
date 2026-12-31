using web_robotics.Models;

namespace web_robotics.Services;

public static class ProjectSearch
{
    public static IEnumerable<ProjectItem> Find(IEnumerable<ProjectItem> projects, string? search,
        string? category = null, string? status = null)
    {
        var aiFilter = ProjectTechnology.IsAiCategory(category);
        var filtered = projects.Where(project =>
            (string.IsNullOrWhiteSpace(status) || status == "All" ||
                string.Equals(project.Status, status, StringComparison.OrdinalIgnoreCase)) &&
            (aiFilter ? ProjectTechnology.UsesAi(project) : ContentChoices.DomainMatches(project.Category, category)));
        if (string.IsNullOrWhiteSpace(search)) return filtered;
        var input = new SiteSearchQuery(search);
        var query = input.Section?.Id == "projects" ? input.Keywords : SiteSearchQuery.Key(search);
        if (query.Length == 0) return filtered;
        // The AI field, keyword search and the assistant should agree on order.
        if (query == "ai")
            return (aiFilter ? filtered : filtered.Where(ProjectTechnology.UsesAi)).OrderByDescending(p => p.Year);
        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
        return filtered.Select(project => (Project: project, Score: Score(project, query, terms)))
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenByDescending(result => result.Project.Year)
            .ThenBy(result => result.Project.Id)
            .Select(result => result.Project);
    }

    private static int Score(ProjectItem project, string query, string[] terms)
    {
        if (terms.Contains("ai") && !ProjectTechnology.UsesAi(project)) return 0;
        var title = SiteSearchQuery.Key(project.Title);
        var domain = SiteSearchQuery.Key(ContentChoices.Domain(project.Category) + " " + project.Category);
        var summary = SiteSearchQuery.Key(project.ShortDescription);
        string? detail = null;
        var score = title == query ? 100 : title.StartsWith(query, StringComparison.Ordinal) ? 70 :
            SiteSearchQuery.Contains(title, query) ? 40 : 0;
        foreach (var term in terms)
        {
            if (SiteSearchQuery.Contains(title, term)) score += 12;
            else if (SiteSearchQuery.Contains(domain, term)) score += 8;
            else if (SiteSearchQuery.Contains(summary, term)) score += 4;
            else if (term == "ai" || SiteSearchQuery.Contains(detail ??= SiteSearchQuery.Key(
                $"{project.TechStack} {project.Specifications} {string.Join(' ', project.KeyFeatures)} {ProjectTechnology.Body(project)}"), term)) score += 1;
            else return 0;
        }
        return score;
    }
}
