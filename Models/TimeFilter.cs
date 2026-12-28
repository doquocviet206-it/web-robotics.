using System.Globalization;

namespace web_robotics.Models;

public sealed class TimeFilter
{
    public string? Period { get; set; }
    public string? From { get; set; }
    public string? To { get; set; }
    public string? Sort { get; set; }
    public bool Active => Period is "today" or "7" or "30" or "month" or "year" or "custom";
    public Dictionary<string, string> Route => new()
    {
        ["period"] = Period ?? "", ["from"] = From ?? "", ["to"] = To ?? "", ["sort"] = Sort ?? ""
    };

    public static DateOnly? ArticleDate(KnowledgeArticle article) =>
        DateOnly.TryParseExact(article.PublishedDate.Trim(), ["d/M/yyyy", "yyyy-MM-dd"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var value) ? value : null;

    private static DateOnly? Parse(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date : null;

    private (DateOnly? Start, DateOnly? End) Bounds()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        return Period switch
        {
            "today" => (today, today),
            "7" => (today.AddDays(-6), today),
            "30" => (today.AddDays(-29), today),
            "month" => (new(today.Year, today.Month, 1), today),
            "year" => (new(today.Year, 1, 1), new(today.Year, 12, 31)),
            "custom" => (Parse(From), Parse(To)),
            _ => (null, null)
        };
    }

    public bool Invalid => Period == "custom" &&
        (Parse(From) is not DateOnly start || Parse(To) is not DateOnly end || start > end);

    public List<T> Apply<T>(IEnumerable<T> items, Func<T, DateOnly?> date, Func<T, int>? year = null, bool preserveOrder = false)
    {
        var (start, end) = Bounds();
        var rows = items.Select(item =>
        {
            var exact = date(item);
            var value = year?.Invoke(item);
            var first = exact ?? (value is >= 1 and <= 9999 ? new DateOnly(value.Value, 1, 1) : null);
            var last = exact ?? (first.HasValue ? new DateOnly(first.Value.Year, 12, 31) : null);
            return (Item: item, First: first, Last: last);
        });
        if (Active)
            rows = Invalid ? rows.Take(0) : rows.Where(row => row.First.HasValue && row.First >= start && row.Last <= end);
        if (preserveOrder && string.IsNullOrEmpty(Sort)) return rows.Select(row => row.Item).ToList();
        return (Sort == "oldest"
            ? rows.OrderBy(row => !row.First.HasValue).ThenBy(row => row.First)
            : rows.OrderByDescending(row => row.First)).Select(row => row.Item).ToList();
    }
}
