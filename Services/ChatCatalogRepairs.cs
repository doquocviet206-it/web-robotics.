using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace web_robotics.Services;

// Store only verified routing identities. Answers and permissions always come
// from the current request's public data, including after a rename or deletion.
public sealed class ChatCatalogRepairs
{
    internal sealed record Target(RoboticsChatKnowledge.Section Section, string Title, string Url, string? Alias);
    private volatile FrozenSet<Target> _current = FrozenSet<Target>.Empty;
    internal IReadOnlySet<Target> Current => _current;
    internal void Replace(IEnumerable<Target> verified) => _current = verified.ToFrozenSet();
}

public partial class RoboticsChatKnowledge
{
    // A scan uses a private snapshot. Unverified routes never affect visitors.
    internal IReadOnlySet<ChatCatalogRepairs.Target>? TrialRoutes { get; set; }

    private static string LiteralKey(string value) => Regex.Replace(
        value.Normalize(NormalizationForm.FormC).Trim().TrimEnd('?', '？').TrimEnd(), @"\s+", " ", RegexOptions.NonBacktracking);

    private static string WithoutMarks(string text) => string.Concat(text.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        .Replace('đ', 'd').Replace('Đ', 'D');

    private ChatbotResponse? LiteralAnswer(string message, IReadOnlySet<ChatCatalogRepairs.Target>? routes)
    {
        var name = LiteralKey(message);
        foreach (var (prefix, kind) in LiteralPrefixes)
        {
            if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            if (MatchLiteralTitle(name[prefix.Length..], kind, routes) is { } answer) return answer;
            break;
        }
        // A title can start with its own category, e.g. "Project Soccer".
        return MatchLiteralTitle(name, Section.All, routes);
    }

    private ChatbotResponse? MatchLiteralTitle(string name, Section section, IReadOnlySet<ChatCatalogRepairs.Target>? routes)
    {
        // Preserve punctuation and any accents supplied. A question typed
        // without accents must still match exactly one public record.
        var unaccented = name == WithoutMarks(name);
        bool IsTitle(string title)
        {
            var key = LiteralKey(title);
            return (unaccented ? WithoutMarks(key) : key).Equals(name, StringComparison.OrdinalIgnoreCase);
        }
        bool Matches(string title, string? alias) =>
            IsTitle(title) || alias != null && IsTitle(alias) || English && IsTitle(Display(title));
        if (name.Length == 0 || routes != null && !routes.Any(r =>
                (section == Section.All || r.Section == section) && Matches(r.Title, r.Alias))) return null;
        var matches = Titles(section)[FoldText(name)].Where(item => Matches(item.Title, item.Alias))
            .DistinctBy(item => item.Url).Take(4).ToArray();
        if (matches.Length > 1 && routes == null)
        {
            // A shared name is not a verified mapping. Give visitors the
            // actual alternatives without storing a preference between them.
            var sources = matches.Select((entry, index) => new ChatSource(
                $"{index + 1}. {Plain(entry.Title, 110)}", entry.Url, Plain(entry.Summary, 100))).ToList();
            return new()
            {
                Mode = "browse",
                Reply = T("Có nhiều mục khớp với tên này. Bạn muốn xem mục nào?",
                    "Several entries match this title. Which one do you mean?") +
                    "\n" + string.Join("\n", sources.Select(s => $"{s.Title}  {s.Excerpt}".TrimEnd())),
                Sources = sources, RelatedLinks = sources.Select(s => s.Url).ToList()
            };
        }
        if (matches is not [var item]) return null;
        var target = new ChatCatalogRepairs.Target(item.Section, item.Title, item.Url, item.Alias);
        if (routes != null && !routes.Contains(target)) return null;

        var title = Plain(item.Title, 160);
        var excerpt = PublicExcerpt(item);
        var heading = Display(title) == title ? title : $"{title} ({Display(title)})";
        var answer = new ChatbotResponse
        {
            Reply = $"{heading}\n{excerpt}",
            Sources = [new(title, item.Url, excerpt)],
            RelatedLinks = [item.Url]
        };
        return AnswersTarget(answer, target, item) ? answer : null;
    }

    private string PublicExcerpt(Entry item)
    {
        var text = Plain($"{item.Summary} {item.Details}", 600);
        return text.Any(char.IsLetterOrDigit) ? text :
            T("Mở liên kết bên dưới để xem nội dung đã công bố.", "Open the link below to view the published entry.");
    }
}
