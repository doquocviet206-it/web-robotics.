using System.Text.RegularExpressions;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    private sealed record Resolution(Section Section, string[] Terms, List<Entry> Focus,
        bool UsesHistory = false, ChatbotResponse? Question = null, Entry? Subject = null);

    private static bool AsksLead(string query) => Has(query, "phu trach", "chu nhiem", "nguoi dung dau", "project lead", "who leads");
    private static bool AsksProjectFact(string query) => AsksLead(query) || RequestsDeployment(query) ||
        Has(query, "thong so", "cau hinh", "phan cung", "cong nghe", "tech stack", "tien do", "tinh trang", "trang thai",
            "giai doan", "hoan thanh chua", "hoan thanh khong");
    private static bool IsComparison(string query) => Has(query, "so sanh", "compare", "vs", "khac nhau", "khac gi");

    // A short subject switch may keep the requested field, never the previous
    // subject. A new explicit operation is always routed on its own.
    private string ContinueQuestion(string query, IReadOnlyList<ChatTurn> history)
    {
        if (history.Count < 2 || !query.StartsWith("con ", StringComparison.Ordinal) ||
            IsComparison(query) || AsksProjectFact(query)) return query;
        var prior = NormalizeQuestion(history[^2].Text);
        var next = query[4..].Replace(" thi sao", "", StringComparison.Ordinal);
        var name = next.StartsWith("du an ", StringComparison.Ordinal) ? next[6..] : next;
        if (!Catalog(Section.Projects, "").Any(p => Normalize(p.Title) == name ||
            SubjectTerms(p) is [var single] && single == name)) return query;
        var field = AsksLead(prior) ? "ai phu trach" :
            Has(prior, "thong so", "cau hinh") ? "thong so" :
            Has(prior, "cong nghe", "tech stack") ? "cong nghe" :
            Has(prior, "tien do", "trang thai") ? "tien do" : null;
        return field == null ? query : $"{field} {next}";
    }

    private static readonly Regex Ordinal = new(
        @"\b(?:thu|so|cai|muc|bai|du an|tai lieu|item|number) (?:thu )?(?<n>[1-9]|nhat|hai|ba|tu|dau tien|dau|cuoi cung|cuoi)\b|\b(?<n>dau tien|cuoi cung|first|second|third|last)\b",
        RegexOptions.NonBacktracking);

    private static int Position(string query) => Ordinal.Match(query).Groups["n"].Value switch
    {
        "dau" or "dau tien" or "nhat" or "first" => 1,
        "hai" or "second" => 2,
        "ba" or "third" => 3,
        "tu" => 4,
        "cuoi" or "cuoi cung" or "last" => -1,
        var value => int.TryParse(value, out var n) ? n : 0
    };

    // A typed choice is equivalent to clicking a clarification chip. Regenerate
    // the choices locally instead of trusting a list of instructions from the client.
    internal string ResolveChoice(string message, string pending, IReadOnlyList<ChatTurn> history)
    {
        var query = NormalizeQuestion(message);
        if (query is [>= '1' and <= '9']) query = "so " + query;
        var index = Position(query);
        if (index == 0 || Ordinal.Replace(query, "").Trim() is not ("" or "chon" or "toi chon" or "minh chon"))
            return message;
        var prior = Search(pending, history);
        if (prior.Mode != "clarify" || prior.Suggestions.Count == 0) return message;
        if (index > prior.Suggestions.Count) return pending;
        return prior.Suggestions[index == -1 ? ^1 : index - 1];
    }

    private ChatbotResponse? Statistics(string query)
    {
        if (!Has(query, "bao nhieu", "so luong", "tong so", "how many", "may du an", "may thanh vien")) return null;
        if (!Regex.IsMatch(query,
            @"\b(?:bao nhieu|may|so luong|tong so|how many) (?:du an|thanh vien|san pham|bai viet|tai lieu|bai bao|cong bo|projects|members|articles|documents|publications)\b",
            RegexOptions.NonBacktracking)) return null;
        // Only answer totals when the user asks about the whole section.
        var filter = Regex.Replace(query, @"\b(bao nhieu|so luong|tong so|how many|may|thanh vien|members|articles|documents|publications|hien tai|hien|tong cong|nay|do|dang nghien cuu)\b",
            " ", RegexOptions.NonBacktracking);
        if (Terms(filter, query).Length > 0 || Has(query, "du an nay", "du an do") ||
            Has(query, "du an") && Has(query, "thanh vien") && !Has(query, "va"))
        {
            if (!IsLabTopic(query) && !MatchesPublicTopic(filter, query) && !Has(query, "du an nay", "du an do")) return null;
            return new() { Reply = "RoboLab chưa có số liệu công khai cho phạm vi bạn hỏi. Bạn có thể xem số liệu tổng của Lab.",
                Suggestions = ["Lab có bao nhiêu dự án?", "Lab có bao nhiêu thành viên?"] };
        }
        var completed = Has(query, "hoan thanh", "completed");
        var counts = new List<string>();
        if (Has(query, "du an", "san pham", "projects"))
            counts.Add(completed ? $"{Projects.Count(p => p.IsCompletedProduct)} sản phẩm hoàn thành" :
                Has(query, "dang nghien cuu") ? $"{Projects.Count(p => Normalize(p.Status) == "dang nghien cuu")} dự án đang nghiên cứu" :
                $"{Projects.Count} dự án");
        if (Has(query, "thanh vien", "members")) counts.Add($"{data.GetMemberCount()} thành viên");
        if (Has(query, "bai viet", "articles")) counts.Add($"{Articles.Count} bài viết đã xuất bản");
        if (Has(query, "tai lieu", "documents")) counts.Add($"{Documents.Count} tài liệu");
        if (Has(query, "cong bo", "bai bao", "publications")) counts.Add($"{Publications.Count} công bố khoa học");
        if (counts.Count == 0) return null;
        return Links("RoboLab hiện có " + string.Join(", ", counts) + ".", "RoboLab qua các con số", "/#lab-numbers");
    }

    private List<Entry> Rank(Section section, string query, string[] terms, bool inScope)
    {
        var ranked = Catalog(section, query)
            .Select(entry => (Entry: entry, Score: Score(entry, query, terms, allowPartialMatch: inScope)))
            .Where(hit => hit.Score > 0)
            .OrderByDescending(hit => hit.Score)
            .Take(4).ToList();
        var best = ranked.FirstOrDefault().Score;
        return ranked.Where(hit => hit.Score * 2 >= best).Select(hit => hit.Entry).ToList();
    }

    // Link identity comes from the current public catalog. Never fetch a supplied URL,
    // use a title from a model reply as a fact, or resolve private or removed records.
    private List<Entry> PreviousItems(string[] references, string query)
    {
        var entries = Catalog(Section.All, query).Concat(Catalog(Section.Magazines, query));
        var matches = entries.Where(item => references.Contains(item.Url)).ToList();
        return references.Select(url => matches.FirstOrDefault(item => item.Url == url)).OfType<Entry>().ToList();
    }

    private static string[] SubjectTerms(Entry entry)
    {
        var terms = Terms(Normalize(entry.Title), entry.Title);
        // Use the public title and its acronyms, including projects added after deployment.
        var words = entry.Title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var key = terms.FirstOrDefault(t => t.Length >= 2 && words.Contains(t.ToUpperInvariant(), StringComparer.Ordinal));
        var keywords = Normalize(entry.Keywords).Split(' ').Take(3).ToHashSet();
        key ??= terms.FirstOrDefault(t => t.Length >= 3 && keywords.Contains(t));
        return key == null ? terms : [key];
    }

    private static ChatbotResponse AskWhich(IEnumerable<Entry> options, string query)
    {
        var prefix = AsksLead(query) ? "Ai phụ trách " :
            GetSection(query) == Section.Docs ? "Tài liệu của " :
            Has(query, "thong so", "cau hinh") ? "Thông số của " :
            Has(query, "tien do", "trang thai") ? "Tiến độ của " :
            Has(query, "cong nghe") ? "Công nghệ của " : "";
        var choices = options.Select(item => prefix + Plain(item.Title, 100)).Distinct().Take(4).ToList();
        return new()
        {
            Mode = "clarify",
            Reply = choices.Count == 0 ? "Bạn có thể cho mình tên dự án hoặc bài viết cụ thể không?" : "Bạn đang hỏi về mục nào?",
            Suggestions = choices
        };
    }

    private Resolution ResolveContext(string query, IReadOnlyList<ChatTurn> history, Section section, string[] terms)
    {
        var result = new Resolution(section, terms, []);
        var position = Position(query);
        var fact = AsksProjectFact(query);
        var comparison = IsComparison(query);
        var configuredFollowUp = _topics.IsFollowUp(query);
        var follow = configuredFollowUp || position != 0 || fact || Has(query, "du an nay", "du an do", "bai nay", "bai do", "cai nay", "cai do",
            "no", "noi them", "chi tiet hon", "giai thich them", "tai o dau", "tac gia", "lien quan", "it", "that project") ||
            terms.Length == 0 && Has(query, "giai thich", "dung de lam gi", "chi tiet", "nguyen ly", "hoat dong", "su dung");

        // Explicit names always take priority over previous turns.
        if (section is Section.All or Section.Projects)
        {
            var named = Catalog(Section.Projects, query).Where(p => Has(query, Normalize(p.Title)) ||
                SubjectTerms(p) is [var single] && single.Length >= 2 && Has(query, single)).Take(4).ToList();
            if (named.Count > 1 && !comparison && (fact || follow))
                return result with { Question = AskWhich(named, query) };
            if (named.Count > 0)
                return new(Section.Projects, terms, named);
        }

        if (!follow) return result;
        var residual = Regex.Replace(Ordinal.Replace(query, " "),
            @"\b(chi tiet hon|noi them|cho biet|du an|do|no|nay|cai|muc|bai viet|bai|ben|ai|chu nhiem|trang thai|tien do|vay|con|chua|hon|it|that|one|tell me more about)\b",
            " ", RegexOptions.NonBacktracking);
        var technicalFollowUp = IsLabTopic(residual) && Has(query, "no", "du an nay", "du an do", "cai nay", "cai do", "it", "that project");
        // A request like "mở hộ t bài viết về dự án này" still refers to the
        // displayed project. Only an actual new subject should break the link.
        if (!configuredFollowUp && !technicalFollowUp && Terms(NavigationSubject(residual), query).Length != 0)
            return result;

        var previous = history.LastOrDefault(t => t.Role == "model");
        // An intervening list of documents or posts about "this project" does not
        // change which project was selected. An ordinal always addresses the latest list.
        if (position == 0 && Has(query, "du an nay", "du an do", "that project"))
        {
            for (var i = history.Count - 1; i >= 3 && previous?.References is { Length: > 0 } refs &&
                refs.All(url => url.StartsWith("/Docs#", StringComparison.Ordinal) || url.StartsWith("/Knowledge/", StringComparison.Ordinal)); i -= 2)
            {
                if (!Has(NormalizeQuestion(history[i - 1].Text), "du an nay", "du an do", "that project")) break;
                previous = history[i - 2];
            }
        }
        if (previous?.References is { Length: > 0 } references)
        {
            var displayed = PreviousItems(references, query);
            if (position == 0 && section != Section.All && displayed.Any(entry => entry.Section == section))
                displayed = displayed.Where(entry => entry.Section == section).ToList();
            if (displayed.Count == 0 || position != 0 && displayed.Count != references.Length ||
                position > displayed.Count || (position == 0 && displayed.Count > 1))
                return result with { Question = AskWhich(displayed, query) };
            var item = displayed[position == -1 ? ^1 : Math.Max(0, position - 1)];
            var target = section == Section.All ? item.Section : section;
            return new(target, SubjectTerms(item), target == item.Section ? [item] : [], true, Subject: item);
        }

        if (position == 0 && previous?.References == null)
        {
            // Older clients and replies without source links can supply a user topic.
            if (history.LastOrDefault(t => t.Role == "user") is { } turn)
            {
                var prior = NormalizeQuestion(turn.Text);
                var priorTerms = Terms(prior, turn.Text);
                if (priorTerms.Length > 0 && (IsLabTopic(prior) || MatchesPublicTopic(prior, turn.Text)))
                    return new(section == Section.All ? GetSection(prior) : section, priorTerms, [], true);
            }
        }
        return result with { Question = AskWhich(Catalog(Section.Projects, ""), query) };
    }

    private static ChatbotResponse Compare(List<Entry> focus) => new()
    {
        Reply = string.Join("\n\n", focus.Select(p => $"**{Plain(p.Title, 140)}**\n{Plain(p.Summary, 240)}")),
        Sources = focus.Select(p => new ChatSource(Plain(p.Title, 160), p.Url, Plain(p.Summary + " " + p.Details, 600))).ToList(),
        RelatedLinks = focus.Select(p => p.Url).ToList(),
        AllowGeneration = true
    };
}
