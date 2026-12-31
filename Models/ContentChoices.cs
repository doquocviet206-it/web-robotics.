using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace web_robotics.Models;

public static class ContentChoices
{
    public const string Other = "__other__";
    public static IReadOnlyList<string> JobTitles { get; } = Array.AsReadOnly(new[]
    {
        "Nghiên cứu viên", "Trợ lý nghiên cứu", "Kỹ sư", "Giảng viên", "Nghiên cứu sinh", "Sinh viên",
        "Chủ nhiệm đề tài", "Điều phối dự án"
    });
    public static IReadOnlyList<string> Domains { get; } = Array.AsReadOnly(new[]
    {
        "Robotics", "Trí tuệ nhân tạo (AI)", "Tự động hóa", "Cơ điện tử", "Internet vạn vật (IoT)",
        "Thị giác máy tính", "Hệ thống nhúng", "Robot công nghiệp", "Robot tự hành", "Công nghệ phần mềm"
    });
    public static IReadOnlyList<string> Features { get; } = Array.AsReadOnly(new[]
    {
        "Điều hướng tự động", "Nhận diện vật thể", "Điều khiển từ xa", "Thu thập dữ liệu",
        "Xử lý hình ảnh", "Tích hợp AI", "Cảnh báo và giám sát"
    });

    // Exact legacy labels map to the current taxonomy without rewriting stored data.
    private static readonly Dictionary<string, string> DomainAliases = new()
    {
        ["ai"] = Domains[1], ["tri tue nhan tao"] = Domains[1],
        ["iot"] = Domains[4], ["internet van vat"] = Domains[4],
        ["vision"] = Domains[5], ["ai & robot vision"] = Domains[5], ["ai & computer vision"] = Domains[5],
        ["tai tao 3d & vr"] = Domains[5],
        ["autonomous"] = Domains[8], ["autonomous mobile robot"] = Domains[8],
        ["autonomous mobile robot (amr)"] = Domains[8], ["robot di dong tu hanh"] = Domains[8],
        ["slam"] = Domains[8], ["slam & dieu huong"] = Domains[8], ["slam & navigation"] = Domains[8],
        ["autonomous drone & agriculture"] = Domains[8],
        ["manipulator & industrial robotics"] = Domains[7],
        ["ros"] = Domains[9], ["ros & middleware"] = Domains[9],
        ["giao thuc"] = Domains[9], ["giao thuc & tich hop he thong"] = Domains[9],
        ["tieu chuan"] = Domains[0], ["tieu chuan & an toan lab"] = Domains[0],
        ["phan cung"] = Domains[6], ["phan cung & dien tu nhung"] = Domains[6],
        ["dieu khien"] = Domains[2], ["dieu khien & dong luc hoc"] = Domains[2], ["tich hop he thong"] = Domains[2],
        ["quadruped & biomimetic robot"] = Domains[0], ["medical & service robotics"] = Domains[0],
        ["humanoid robotics"] = Domains[0], ["robot quay phim"] = Domains[0]
    };

    private static readonly Dictionary<string, string> DomainNames = Domains.ToDictionary(SearchKey);

    public static string SearchKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var normalized = value.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            var lower = char.ToLowerInvariant(ch);
            result.Append(lower == 'đ' ? 'd' : lower);
        }
        return Regex.Replace(result.ToString(), @"\s+", " ").Trim();
    }

    public static string Clean(string? text) => Regex.Replace(text?.Trim() ?? "", @"\s+", " ").Normalize();

    public static string Domain(string? value)
    {
        var key = SearchKey(value);
        if (DomainAliases.TryGetValue(key, out var standard)) return standard;
        return DomainNames.TryGetValue(key, out var name) ? name : Clean(value);
    }

    public static bool DomainMatches(string? value, string? filter) =>
        string.IsNullOrWhiteSpace(filter) || filter == "All" || SearchKey(Domain(value)) == SearchKey(Domain(filter));

    public static List<string> DomainOptions(IEnumerable<string> existing) => Domains
        .Concat(existing.Select(Domain).Where(value => value.Length > 0 && value != "All" && value != Other))
        .DistinctBy(SearchKey).ToList();

    public static bool TryChoice(string? selected, string? custom, int maxLength, bool required, out string value)
    {
        var isOther = selected == Other;
        var raw = isOther ? custom : selected;
        value = Clean(raw);
        return value.Length <= maxLength && raw?.Any(char.IsControl) != true &&
            value != Other && (!isOther && !required || value.Length > 0);
    }
}

public record ChoiceField(string Id, string Name, string Label, string Value,
    IReadOnlyList<string> Options, int MaxLength, bool Required = false);
