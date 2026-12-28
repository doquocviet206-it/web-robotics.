using web_robotics.Models;

namespace web_robotics.Services;

public static class ProjectSearch
{
    public static IEnumerable<ProjectItem> Find(IEnumerable<ProjectItem> projects, string? search,
        string? category = null, string? status = null)
    {
        var filtered = projects.Where(project => ContentChoices.DomainMatches(project.Category, category) &&
            (string.IsNullOrWhiteSpace(status) || status == "All" ||
                string.Equals(project.Status, status, StringComparison.OrdinalIgnoreCase)));
        var query = ContentChoices.SearchKey(search);
        if (query.Length == 0) return filtered;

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
        var title = ContentChoices.SearchKey(project.Title);
        var domain = ContentChoices.SearchKey(ContentChoices.Domain(project.Category) + " " + project.Category);
        var summary = ContentChoices.SearchKey(project.ShortDescription);
        var detail = ContentChoices.SearchKey(project.DetailedDescription + " " + project.TechStack);
        var score = title == query ? 100 : title.StartsWith(query, StringComparison.Ordinal) ? 70 : title.Contains(query) ? 40 : 0;
        foreach (var term in terms)
        {
            if (title.Contains(term)) score += 12;
            else if (domain.Contains(term)) score += 8;
            else if (summary.Contains(term)) score += 4;
            else if (detail.Contains(term)) score += 1;
            else return 0;
        }
        return score;
    }
}
