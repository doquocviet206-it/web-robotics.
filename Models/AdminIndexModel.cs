namespace web_robotics.Models;

public class AdminRow
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string Category { get; init; } = "";
    public string Detail { get; init; } = "";
    public string? Slug { get; init; }
    public int? Year { get; init; }
}

public class AdminIndexModel
{
    public const int PageSize = 10;
    public string Tab { get; init; } = "projects";
    public string Query { get; init; } = "";
    public string Category { get; init; } = "";
    public int Page { get; init; } = 1;
    public int Total { get; init; }
    public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
    public IReadOnlyList<AdminRow> Rows { get; init; } = [];
    public IReadOnlyList<string> Categories { get; init; } = [];
    public object? Editor { get; init; }
}

public record AdminField(string Name, string Label, object? Value, string Kind = "text", string[]? Options = null);
