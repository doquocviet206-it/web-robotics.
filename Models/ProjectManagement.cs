namespace web_robotics.Models;

public sealed class ProjectFilters
{
    public string? Q { get; set; }
    public string? Category { get; set; }
    public string? Status { get; set; }
    public string? Lead { get; set; }
    public string? Visibility { get; set; }
    public int? Year { get; set; }
    public string? Sort { get; set; }
    public bool Trash { get; set; }
    public int Page { get; set; } = 1;

    public Dictionary<string, string> Route(int? page = null)
    {
        var route = new Dictionary<string, string> { ["tab"] = "projects", ["page"] = (page ?? Page).ToString() };
        if (Trash) route["trash"] = "true";
        if (Year.HasValue) route["year"] = Year.Value.ToString();
        foreach (var (key, value) in new[] { ("q", Q), ("category", Category), ("status", Status),
            ("lead", Lead), ("visibility", Visibility), ("sort", Sort) })
            if (!string.IsNullOrWhiteSpace(value)) route[key] = value;
        return route;
    }
}

public sealed record ProjectManagement(ProjectFilters Filter, List<ProjectItem> Rows,
    string[] Categories, string[] Statuses, int[] Years, string[] Leads,
    IReadOnlyDictionary<int, DateTime> Updates, int Total, int Pages, int ActiveCount);

public sealed class ProjectChange
{
    public string? NewStatus { get; set; }
    public string? NewCategory { get; set; }
    public int? Percent { get; set; }
    public string? LeadName { get; set; }
    public string? Team { get; set; }
    public string? PublishAt { get; set; }
    public long? ChangeId { get; set; }
    public bool Before { get; set; }
    public int? ExpectedVersion { get; set; }
}

public sealed record ProjectPanel(ProjectItem Project, ProjectFilters Filter, string Mode,
    string[] Names, List<web_robotics.Data.ContentChange> History, int HistoryPage, bool More);
