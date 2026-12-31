using System.Text;
using System.Text.RegularExpressions;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    private static readonly (Section Section, string Vi, string En)[] ContentTypes =
    [
        (Section.Projects, "dự án", "project"),
        (Section.Blog, "bài viết", "article"),
        (Section.Docs, "tài liệu", "document"),
        (Section.Research, "công bố", "publication"),
        (Section.Magazines, "tạp chí", "magazine")
    ];
    private static readonly (string Prefix, Section Section)[] LiteralPrefixes =
    [
        // The two languages of the question buttons on the detail pages.
        ("Cho tôi biết thêm chi tiết về dự án ", Section.Projects),
        ("Tell me more about the project ", Section.Projects),
        ("Giải thích thêm về nội dung: ", Section.Blog),
        ("Explain the article ", Section.Blog),
        .. ContentTypes.SelectMany(type =>
            new[] { $"Chi tiết {type.Vi} ", $"chi tiet {FoldText(type.Vi)} ", $"Details of {type.En} ",
                $"Thông tin {type.Vi} ", $"Tell me about the {type.En} ", $"{type.Vi} ", $"{type.En} " }
                .Select(prefix => (prefix, type.Section)))
    ];

    // These indexes are scoped to this request (or a single monitoring pass).
    // A change to visibility or a scheduled publication takes effect on the next request.
    private readonly Dictionary<(Section, bool), ILookup<string, Entry>> _titles = [];

    private ILookup<string, Entry> Titles(Section section)
    {
        if (_titles.TryGetValue((section, English), out var titles)) return titles;
        IEnumerable<(string Key, Entry Item)> Names()
        {
            foreach (var item in Catalog(section, ""))
            {
                yield return (FoldText(item.Title), item);
                if (item.Alias is { Length: > 0 }) yield return (FoldText(item.Alias), item);
                var translated = Display(item.Title);
                if (translated != item.Title) yield return (FoldText(translated), item);
            }
        }
        return _titles[(section, English)] = Names().ToLookup(p => p.Key, p => p.Item);
    }

    private static readonly Regex TitleLookup = new(
        @"^(?:cho minh |minh muon |please )?(?:xem |tim |show me )?" +
        @"(?:(?<field>chi tiet|thong tin(?: chi tiet)?|tom tat|gioi thieu|details?|information|tell me|" +
        @"(?:ai )?phu trach|chu nhiem|thong so|cau hinh|cong nghe|tien do|trang thai)(?: (?:ve|cua|about|for|of|on))? )?" +
        @"(?:the )?(?<type>du an|de tai|projects?|bai viet|articles?|tai lieu|documents?|docs|cong bo khoa hoc|cong bo|bai bao|publications?|papers?|tap chi|magazines?) (?<title>.+)$",
        RegexOptions.NonBacktracking);
    private static readonly Regex ProjectQuestionEnding = new(
        @" (?:chi tiet|details|la gi|(?:do )?ai phu trach|(?:su )?dung cong nghe gi|(?:tech stack|thong so|tien do)(?: la gi)?)$",
        RegexOptions.NonBacktracking);

    // Folding the lookup key is useful for candidate discovery, but C, C# and
    // C++ must still be distinguished even after one of them is unpublished.
    private static readonly Regex TitleWord = new(@"[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd}]*[+#]*", RegexOptions.NonBacktracking);
    private static string[] TitleWords(string text) => TitleWord.Matches(text.Normalize(NormalizationForm.FormC))
        .Select(m => m.Value.ToLowerInvariant()).ToArray();

    // Only a request naming a collection can match a short fragment. Bare
    // questions must match an entire public title, never a random word in a body.
    private Resolution? ResolveTitle(string query, string original, bool bare = false)
    {
        var raw = FoldText(original);
        var lookup = TitleLookup.Match(raw);
        if (!lookup.Success) lookup = TitleLookup.Match(query);
        if (!bare && !lookup.Success) return null;
        var section = bare ? Section.All : lookup.Groups["type"].Value switch
        {
            "du an" or "de tai" or "project" or "projects" => Section.Projects,
            "bai viet" or "article" or "articles" => Section.Blog,
            "tai lieu" or "document" or "documents" or "docs" => Section.Docs,
            "tap chi" or "magazine" or "magazines" => Section.Magazines,
            _ => Section.Research
        };
        var subject = bare ? raw : lookup.Groups["title"].Value;
        var field = bare ? "" : lookup.Groups["field"].Value;
        var detail = field is "chi tiet" or "thong tin" or "thong tin chi tiet" or "details" or "detail";
        if (!bare && !detail)
        {
            if (IsComparison(query) || Position(query) != 0) return null;
            if (section == Section.Projects) subject = ProjectQuestionEnding.Replace(subject, "");
            if (subject is "ai" or "robot" or "lab" or "robolab") return null;
        }
        if (subject.Length == 0 || !detail && subject is "nay" or "do" or "nao" or "gi" or "this" or "that") return null;
        var indexes = bare ? ContentTypes.Select(t => Titles(t.Section)).ToArray() : [Titles(section)];
        var exact = indexes.SelectMany(index => index[subject]).DistinctBy(e => e.Url).ToList();
        if (bare && exact.Count == 0) return null;
        var requested = subject.Split(' ');
        // Keep the original spelling for the name only. "chi tiết dự án bo"
        // has accents in the instruction but none in the distinguishing word.
        var words = TitleWords(original);
        var folded = words.Select(FoldText).ToArray();
        var spelling = requested;
        for (var i = words.Length - requested.Length; i >= 0; i--)
        {
            if (!folded.AsSpan(i, requested.Length).SequenceEqual(requested)) continue;
            spelling = words[i..(i + requested.Length)];
            break;
        }

        bool MatchTitle(string title)
        {
            var tokens = TitleWords(title);
            for (var start = 0; start <= tokens.Length - requested.Length; start++)
            {
                var i = 0;
                for (; i < requested.Length; i++)
                {
                    var word = tokens[start + i];
                    if (spelling[i] == requested[i] && word[^1] is not ('+' or '#')) word = FoldText(word);
                    if (word != spelling[i]) break;
                }
                if (i == requested.Length) return true;
            }
            return false;
        }
        bool Matches(Entry item) => MatchTitle(item.Title) ||
            item.Alias != null && MatchTitle(item.Alias) ||
            English && Display(item.Title) != item.Title && MatchTitle(Display(item.Title));

        var best = exact.Where(Matches).ToList();
        if (best.Count == 0 && !bare && subject is not ("nay" or "do" or "nao" or "gi" or "this" or "that"))
        {
            best = indexes[0].Where(group => Has(group.Key, subject)).SelectMany(group => group)
                .DistinctBy(item => item.Url).Where(Matches).ToList();
        }
        if (best.Count == 0)
        {
            // A folded exact hit rejected on spelling (e.g. C++ vs C#)
            // must not come back as the top result from the fuzzy ranker.
            if (exact.Count == 0 && (!detail || Position(query) != 0 || Has(subject, "nay", "do"))) return null;
            if (bare) section = exact[0].Section;
            var url = section switch
            {
                Section.Projects => "/Projects", Section.Blog => "/Knowledge", Section.Docs => "/Docs",
                Section.Research => "/Research", _ => "/tap-chi"
            };
            return new(section, requested, [], Question: Links(T(
                "Mình chưa tìm thấy nội dung công khai khớp với tên này. Bạn thử nhập tên đầy đủ hoặc xem danh sách bên dưới nhé.",
                "I couldn't find a public entry with that name. Try the full title or check the list below."),
                T("Xem danh sách", "View list"), url));
        }
        if (best.Count > 1)
        {
            if (bare || best.Select(e => e.Title).Distinct().Count() < best.Count)
            {
                var sources = best.Take(4).Select(e => new ChatSource(e.Title, e.Url, "")).ToList();
                return new(section, requested, [], Question: new()
                {
                    Mode = "browse",
                    Reply = T("Có nhiều kết quả trùng tên. Bạn có thể mở từng mục bên dưới.",
                        "Several entries share this title. Open a matching entry below."),
                    Sources = sources, RelatedLinks = sources.Select(s => s.Url).ToList()
                });
            }
            var type = ContentTypes.Single(t => t.Section == section);
            var prefix = AsksProjectFact(query) ? null : T($"Chi tiết {type.Vi} ", $"Details of {type.En} ");
            return new(section, requested, [], Question: AskWhich(best, query, prefix));
        }
        var match = best[0];
        // Query-specific fields such as the project lead are read from the same
        // public snapshot, separate from the title used to choose the record.
        if (!bare && !detail && section == Section.Projects && AsksProjectFact(query))
            match = Catalog(section, query).FirstOrDefault(p => p.Url == match.Url) ?? match;
        return new(match.Section, requested, [match]);
    }

    internal IEnumerable<ChatCatalogRepairs.Target> PublicTargets() =>
        ContentTypes.SelectMany(type => Catalog(type.Section, ""))
            .Select(item => new ChatCatalogRepairs.Target(item.Section, item.Title, item.Url, item.Alias));

    private bool AnswersTarget(ChatbotResponse answer, ChatCatalogRepairs.Target target, Entry? item = null)
    {
        if (answer.Mode != "local" || answer.AllowGeneration || answer.Options.Count != 0 ||
            answer.RelatedLinks is not [var link] || link != target.Url ||
            answer.Sources is not [var source] || source.Url != target.Url) return false;

        // Check the actual public fields in this language, independently of
        // the excerpt that the assistant claims it returned.
        item ??= Titles(target.Section)[FoldText(target.Title)]
            .FirstOrDefault(e => e.Title == target.Title && e.Url == target.Url);
        if (item == null) return false;
        var title = Plain(target.Title, 160);
        return title.Length > 0 && (source.Title == title || source.Title == Display(title)) &&
            source.Excerpt == PublicExcerpt(item) && answer.Reply.Contains(title, StringComparison.Ordinal) &&
            answer.Reply.Contains(source.Excerpt, StringComparison.Ordinal);
    }

    internal async Task<bool> CheckTargetAsync(ChatCatalogRepairs.Target target,
        RoboticsAssistantService assistant, CancellationToken token)
    {
        var type = ContentTypes.Single(t => t.Section == target.Section);
        var vietnamese = await assistant.ProbeAsync($"Chi tiết {type.Vi} {target.Title}", token);
        var viMatches = !English && AnswersTarget(vietnamese, target);
        var english = await assistant.ProbeAsync($"Details of {type.En} {target.Title}", token);
        return viMatches && English && AnswersTarget(english, target);
    }
}
