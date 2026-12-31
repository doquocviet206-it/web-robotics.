using System.Text.RegularExpressions;
using web_robotics.Models;

namespace web_robotics.Services;

public sealed record SearchSection(string Id, string Name, string Icon, string Url, params string[] Aliases);

public sealed class SiteSearchQuery
{
    public static readonly SearchSection[] Sections =
    [
        new("projects", "Dự án", "bi-cpu", "/Projects", "du an", "duan", "projects", "project"),
        new("knowledge", "Kiến thức", "bi-journal-code", "/Knowledge", "kien thuc", "kienthuc",
            "bai viet", "baiviet", "bai blog", "blog", "knowledge", "articles", "article", "posts"),
        new("research", "Công bố khoa học", "bi-award", "/Research", "cong bo khoa hoc", "cong bo",
            "bai bao khoa hoc", "bai bao", "cong trinh nghien cuu", "nghien cuu", "research", "publications", "publication", "papers"),
        new("docs", "Tài liệu", "bi-file-earmark-text", "/Docs", "tai lieu", "tailieu", "docs", "documents", "document"),
        new("magazines", "Tạp chí", "bi-journal-bookmark", "/tap-chi", "tap chi", "tapchi", "magazine", "magazines", "journal"),
        new("pages", "Trang thông tin", "bi-globe2", "/")
    ];

    private static readonly Regex Symbols = new(@"[^\p{L}\p{Nd}]+", RegexOptions.NonBacktracking);
    private static readonly Regex Prefix = new(
        @"^(?:(?:(?:toi|minh|em|t) (?:muon|can)|cho (?:toi|minh|em|t|tao|xem)|lam sao de|vui long|giup (?:toi|minh|t)|" +
        @"tim kiem|tim hieu ve|tim|xin|xem het|xem|doc|mo|tai ve|liet ke|danh sach|tat ca|toan bo|(?:mot|1) (?:so|vai)|" +
        @"nhung|cac|muc|phan|chuyen muc|show me|search for|find|list|all|the) +)+",
        RegexOptions.NonBacktracking);
    private static readonly Regex LeadingWords = new(
        @"^(?:(?:lien quan den|co lien quan den|noi ve|viet ve|ve|cua|trong|tai|cho|tu|about|on|for|by|of) +)+",
        RegexOptions.NonBacktracking);

    // Both search boxes accept the short forms used in chat. Only collapse
    // an entire list request, never discard extra topic or status keywords.
    private static readonly Regex AiProjects = new(
        @"^(?:(?:ds )?(?:du an|duan|da|d a|sp)(?: nao)?(?: co)?(?: su dung| sd| ung dung| dung| tich hop)?(?: cong nghe| cn)? ai|" +
        @"(?:which |what )?(?:robolab )?(?:projects?|projs?|pjs?)(?: that)?(?: use| uses| using| with| utilize| utilizing)? ai(?: technology)?|" +
        @"ai (?:projects?|projs?|pjs?))$", RegexOptions.NonBacktracking);

    public string Original { get; }
    public SearchSection? Section { get; }
    public string Keywords { get; }
    public string[] Terms { get; }
    public int? IssueNumber { get; }
    public bool Newest { get; }
    public bool HasTerms => Terms.Length != 0;
    public bool IsNoise => Original.Length > 0 && !HasTerms && Section == null && !Newest;

    public SiteSearchQuery(string? input)
    {
        Original = input?.Trim() ?? "";
        var text = Prefix.Replace(Key(Original), "");
        if (AiProjects.IsMatch(text)) text = "projects ai";
        text = Regex.Replace(text, @" (?:la gi|o dau|nhu the nao|giup toi|giup minh|voi|nhe)$", "");
        Newest = Regex.IsMatch(text, @"\b(moi nhat|gan day|latest|newest)\b");
        if (Newest) text = Regex.Replace(text, @"\b(moi nhat|gan day|latest|newest)\b", "").Trim();
        text = Prefix.Replace(text, "");
        foreach (var section in Sections)
        {
            var alias = section.Aliases.FirstOrDefault(a => text == a || text.StartsWith(a + " ", StringComparison.Ordinal));
            if (alias == null) continue;
            Section = section;
            text = LeadingWords.Replace(text[alias.Length..].Trim(), "");
            break;
        }

        if (Section?.Id == "magazines")
        {
            var number = Regex.Match(text, @"^(?:robolab )?(?:so |issue )?([0-9]{1,3})(?: |$)");
            if (number.Success)
            {
                IssueNumber = int.Parse(number.Groups[1].Value);
                text = text[number.Length..];
            }
        }
        if (Section != null && text is "robolab" or "lab" or "phong lab" or "tat ca" or "da xuat ban") text = "";
        if (Section != null) text = Regex.Replace(text, @" (?:cua |tai )?(?:robolab|phong lab)$", "");
        if (Section?.Id == "projects" && text is "da trien khai" or "da duoc trien khai" or "da thuc hien")
            text = "";
        if (text is "gioi thieu ve phong lab" or "gioi thieu ve robolab") text = "gioi thieu";
        Keywords = text;
        Terms = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
    }

    public static string Key(string value)
    {
        var key = Symbols.Replace(ContentChoices.SearchKey(value).Replace("c++", "cplusplus").Replace("c#", "csharp"), " ").Trim();
        return (" " + key + " ")
            .Replace(" a i ", " ai ").Replace(" ros 2 ", " ros2 ").Replace(" ros 1 ", " ros1 ")
            .Replace(" robo lab ", " robolab ").Replace(" robotlab ", " robolab ")
            .Replace(" tri tue nhan tao ", " ai ").Replace(" artificial intelligence ", " ai ")
            .Replace(" thi giac may tinh ", " computer vision ").Replace(" internet van vat ", " iot ")
            .Replace(" tu dong hoa ", " automation ").Replace(" cam bien ", " sensor ")
            .Replace(" hoc may ", " machine learning ").Trim();
    }

    internal static bool Contains(string field, string term)
    {
        if (term.Length > 2 && !char.IsDigit(term[0])) return field.Contains(term, StringComparison.Ordinal);
        // "AI" must not match "tài liệu", nor issue 1 match issue 10.
        return (" " + field + " ").Contains(" " + term + " ", StringComparison.Ordinal);
    }

    // Favor an exact title, then a phrase, then words scattered across public fields.
    public int Score(string title, string metadata, string summary, string body, out string? bodyMatch)
    {
        bodyMatch = null;
        if (!HasTerms) return 1;
        var name = Key(title);
        var tags = Key(metadata);
        var intro = Key(summary);
        string? full = null;
        var score = name == Keywords ? 200 : name.StartsWith(Keywords, StringComparison.Ordinal) ? 100 :
            Contains(name, Keywords) ? 65 : 0;
        foreach (var term in Terms)
        {
            if (Contains(name, term)) score += 25;
            else if (Contains(tags, term)) score += 12;
            else if (Contains(intro, term)) score += 8;
            else if (Contains(full ??= Key(body), term))
            {
                bodyMatch ??= term;
                score++;
            }
            else return 0;
        }
        return score;
    }
}
