using System.Globalization;
using web_robotics.Models;

namespace web_robotics.Services;

public static class ProjectWorkflow
{
    public const string Active = "Đang nghiên cứu";
    public const string Completed = "Đã hoàn thành";

    public static void SetStatus(ProjectItem project, string status)
    {
        project.Status = status;
        project.IsCompletedProduct = status == Completed;
        if (project.IsCompletedProduct) project.Progress = 100;
        else if (project.Progress == 100) project.Progress = 0;
    }

    public static bool TryTeam(string? lead, string? members, out string? team)
    {
        team = null;
        if (string.IsNullOrWhiteSpace(lead) || lead.Length > 200 || lead.Any(char.IsControl) ||
            members?.Length > 10000) return false;
        var names = (members ?? "").Split(['\n', '\r', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(ContentChoices.Clean).Where(s => s.Length > 0 && !s.Equals(lead.Trim(), StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (names.Length > 100 || names.Any(s => s.Length > 200 || s.Any(char.IsControl))) return false;
        if (names.Length > 0) team = string.Join("\n", names);
        return true;
    }

    public static bool TrySchedule(string? local, out DateTime utc)
    {
        utc = default;
        if (!DateTime.TryParseExact(local, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date) || date.Year < 2000) return false;
        utc = DateTime.SpecifyKind(date.AddHours(-7), DateTimeKind.Utc);
        return utc > DateTime.UtcNow;
    }

    public static string Visibility(ProjectItem p) => p.DeletedUtc.HasValue ? "Thùng rác"
        : p.IsHidden ? "Đã ẩn" : p.IsScheduled ? "Đã lên lịch" : "Công khai";
}
