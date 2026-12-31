using System.Text.RegularExpressions;

namespace web_robotics.Services;

public enum TranslationKind { Text, Title, Feature }

internal static class TechnicalTranslation
{
    // Supply the same context when preparing a publication and on the first EN request.
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Định vị trong nhà"] = "Indoor localization",
        ["Định vị ngoài trời"] = "Outdoor localization",
        ["Thị giác máy tính"] = "Computer vision",
        ["Điều khiển chuyển động"] = "Motion control",
        ["Động học thuận"] = "Forward kinematics",
        ["Động học nghịch"] = "Inverse kinematics",
        ["Động lực học"] = "Dynamics",
        ["Bám quỹ đạo"] = "Trajectory tracking",
        ["Tránh vật cản"] = "Obstacle avoidance"
    };

    private static readonly Regex Warehouse = new(@"\btrong kho(?=$|[.,;:!?]|\s+(?:bằng|với|dùng|sử dụng|và|khi|tại)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Robotics = new(@"\b(?:robot|AGV|AMR|LiDAR|xe tự hành|cảm biến|băng tải)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string? Label(string source)
    {
        var hashtag = source.StartsWith('#');
        var text = hashtag ? source[1..].TrimStart() : source;
        return Labels.TryGetValue(text, out var label) ? (hashtag ? "#" + label : label) : null;
    }

    public static async Task<string> TranslateAsync(IEnglishTranslator model, string source, TranslationKind kind,
        CancellationToken token)
    {
        var hashtag = source.StartsWith('#') && !source.StartsWith("##");
        var text = hashtag ? source[1..].TrimStart() : source;
        if (Robotics.IsMatch(text)) text = Warehouse.Replace(text, "trong nhà kho");
        var prefix = kind switch
        {
            TranslationKind.Title => "Tiêu đề: ",
            TranslationKind.Feature => "Tính năng: ",
            _ => ""
        };
        var english = await model.TranslateAsync(prefix + text, token);
        if (prefix.Length > 0)
        {
            var heading = kind == TranslationKind.Feature ? "Features?|Functionality|Functions?" : "Title|Heading";
            english = Regex.Replace(english, $@"^(?:{heading})\s*[:：]\s*", "",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        return hashtag ? "#" + english.TrimStart('#', ' ') : english;
    }

    // Compare values paired with their units, including repeated readings. Keep
    // decimal commas and decimal points equivalent, but never convert units.
    private static readonly Regex Measurement = new(
        @"(?<![\w.,])(?<number>[+\-−]?\d+(?:[.,]\d+)?)\s*(?<unit>mm|cm|km|m/s²|m/s|m|mg|kg|g|ms|µs|s|Hz|kHz|MHz|GHz|mV|kV|V|mA|A|kW|W|rpm|°C|%)(?![\w/])",
        RegexOptions.CultureInvariant);
    private static readonly Regex Identifier = new(
        @"\b(?:LiDAR|AMCL|SLAM|EKF|IMU|GPS|RGB|MQTT|STM32\w*|OpenCV|Nav2|ROS\s*2|RoboLab|PID|PLC|CAN|AGV|UAV)\b",
        RegexOptions.CultureInvariant);
    private static readonly Regex Number = new(@"\d+(?:[.,]\d+)?", RegexOptions.NonBacktracking);

    private static IEnumerable<string> Measurements(string text) =>
        Measurement.Matches(text).Select(m => m.Groups["number"].Value.Replace(',', '.').Replace('−', '-') +
            m.Groups["unit"].Value).Order(StringComparer.Ordinal);

    public static bool PreservesTechnicalDetails(string source, string english)
    {
        if (!Measurements(source).SequenceEqual(Measurements(english))) return false;
        // Trial counts, dates and device numbers can have no unit. Preserve repeated
        // values even when English word order differs or a written number becomes a digit.
        var numbers = Number.Matches(english).CountBy(m => m.Value.Replace(',', '.')).ToDictionary();
        foreach (Match number in Number.Matches(source))
        {
            var value = number.Value.Replace(',', '.');
            if (!numbers.TryGetValue(value, out var count) || count == 0) return false;
            numbers[value] = count - 1;
        }
        foreach (Match term in Identifier.Matches(source))
        {
            var pattern = term.Value.StartsWith("ROS", StringComparison.Ordinal) ? @"ROS\s*2" : Regex.Escape(term.Value);
            if (!Regex.IsMatch(english, $@"\b{pattern}s?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                return false;
        }
        return true;
    }
}
