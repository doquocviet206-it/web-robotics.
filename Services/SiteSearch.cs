using web_robotics.Models;

namespace web_robotics.Services;

public sealed record SiteHit(SearchSection Section, string Title, string Url, string Category, string Summary,
    string Credit, string Detail, DateOnly? Date, int Year, int Score, bool UsesAi = false);

// Built from the same public records as the destination pages on every request.
// A withdrawn article must disappear from suggestions and magazine matches immediately.
public sealed class SiteSearch(RoboticsDataService data, SiteThemeSettings? settings = null)
{
    public HashSet<string> Categories { get; } = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, SearchSection> Sections = SiteSearchQuery.Sections.ToDictionary(s => s.Id);

    public List<SiteHit> Find(SiteSearchQuery query, string? category, TimeFilter time, string scope = "all", bool categoriesOnly = false)
    {
        var hits = new List<SiteHit>();
        bool Include(string section) => scope == "all" || scope == section;
        var aiFilter = ProjectTechnology.IsAiCategory(category);
        void Match(string group, string title, string url, string domain, string summary, string credit,
            string metadata = "", string body = "", DateOnly? date = null, int year = 0, string detail = "", bool usesAi = false)
        {
            if (!string.IsNullOrWhiteSpace(domain)) Categories.Add(domain);
            if (usesAi) Categories.Add(ContentChoices.Domains[1]);
            if (categoriesOnly || !Include(group)) return;
            if (!string.IsNullOrWhiteSpace(category) && !(aiFilter && usesAi) && !ContentChoices.DomainMatches(domain, category)) return;
            if (query.IssueNumber != null && group != "magazines") return;
            var dateKey = date?.ToString("dd/MM/yyyy") ?? (year > 0 ? year.ToString() : "");
            // An AI-only project lookup is a filter. A title containing AI should not outrank newer matches.
            var filterByAi = usesAi && query.Keywords == "ai";
            var score = query.Score(filterByAi ? "" : title, $"{domain} {credit} {metadata} {detail} {dateKey}", summary, body, out var word);
            if (score == 0) return;
            hits.Add(new(Sections[group], title, url, domain, Excerpt(word == null ? summary : body, word),
                credit, detail, date, date?.Year ?? year, score, usesAi));
        }

        if (Include("projects"))
        {
            foreach (var p in data.GetProjects())
            {
                var body = query.HasTerms && !categoriesOnly ? ProjectTechnology.Body(p) : null;
                var usesAi = ProjectTechnology.AiEvidence(p, body) != null;
                if (query.Terms.Contains("ai") && !usesAi)
                {
                    Categories.Add(ContentChoices.Domain(p.Category));
                    continue;
                }
                Match("projects", p.Title, "/Projects/Detail/" + Uri.EscapeDataString(p.Slug), ContentChoices.Domain(p.Category),
                    p.ShortDescription, p.LeadResearcher, $"{p.Category} {p.TechStack} {p.Specifications} " +
                    $"{p.AuthorJobTitle} {p.AuthorOrganization} {string.Join(' ', p.KeyFeatures)} {(usesAi ? "AI" : "")}", body ?? "", year: p.Year, detail: p.Status, usesAi: usesAi);
            }
        }

        var articles = Include("knowledge") || Include("magazines") ? data.GetKnowledgeArticles().ToDictionary(a => a.Id) : [];
        var texts = new Dictionary<int, string>();
        foreach (var a in articles.Values)
        {
            texts[a.Id] = query.HasTerms && !categoriesOnly ? MarkdownContentHelper.SearchText(a.ContentMarkdown) : "";
            Match("knowledge", a.Title, "/Knowledge/Detail/" + Uri.EscapeDataString(a.Slug), ContentChoices.Domain(a.Category),
                a.Summary, a.Author, $"{a.Category} {a.Level} {a.AuthorJobTitle} {a.AuthorOrganization} {string.Join(' ', a.Tags)}",
                texts[a.Id], TimeFilter.ArticleDate(a), detail: a.ReadTimeMinutes > 0 ? $"{a.ReadTimeMinutes} phút đọc" : "");
        }

        if (Include("research"))
        {
            foreach (var p in data.GetPublications())
                Match("research", p.Title, "/Research#paper-" + p.Id, p.Category, p.Abstract, p.Authors,
                    $"{p.JournalOrConference} {p.CitationRank}", year: p.Year, detail: p.Doi);
        }

        if (Include("docs"))
        {
            foreach (var doc in data.GetLabDocs())
                Match("docs", doc.Title, "/Docs#doc-" + doc.Id, doc.Category, doc.Description, doc.Version,
                    $"{doc.TargetAudience} {doc.FileSize} {Path.GetExtension(doc.DownloadOrViewUrl)}");
        }

        if (Include("magazines"))
        {
            foreach (var issue in data.GetPublishedIssues())
            {
                if (query.IssueNumber != null && issue.Number != query.IssueNumber) continue;
                var entries = issue.Entries.OrderBy(e => e.Position).Select(e => articles.GetValueOrDefault(e.ArticleId))
                    .OfType<KnowledgeArticle>();
                var body = !query.HasTerms || categoriesOnly ? "" : string.Join('\n', entries.Select(a =>
                    $"{a.Title} {a.Author} {a.Category} {a.Summary} {texts[a.Id]}"));
                Match("magazines", issue.Name, "/tap-chi/" + issue.Id, issue.Topic, issue.Introduction, issue.Editor,
                    $"issue {issue.Number}", body, issue.ReleaseDate, detail: $"Số {issue.Number}");
            }
        }

        Match("pages", "Trang chủ", "/", "", settings?.HeroSubtitle is { Length: > 0 } intro
            ? intro : SiteThemeSettings.DefaultHeroSubtitle, "", $"home about giới thiệu phòng lab {settings?.SiteName} {settings?.HeroTitle}");
        Match("pages", "Liên hệ và hợp tác", "/Home/Contact", "",
            "Trao đổi với RoboLab về đề tài nghiên cứu hoặc ứng dụng robot.", "",
            "contact email địa chỉ phòng lab chuyển giao dự án công nghệ");
        Match("pages", "Lĩnh vực nghiên cứu", "/#research-fields", "",
            "Robot tự hành, thị giác máy tính, trí tuệ nhân tạo, tự động hóa công nghiệp, hệ thống nhúng, tái tạo không gian 3D và điều khiển chuyển động.",
            "", "research fields robot di động AGV AMR camera cảm biến nhận diện đối tượng học máy ra quyết định PLC vi điều khiển giao tiếp cảm biến thực tế ảo mô hình động học bám quỹ đạo");
        Match("pages", "Bên trong RoboLab", "/#lab-space-title", "",
            "Tại RoboLab, nhóm nghiên cứu thiết kế, chế tạo và thử nghiệm robot từ những linh kiện đầu tiên đến nguyên mẫu hoàn chỉnh.",
            "", "hình ảnh phòng lab thư viện ảnh bố trí linh kiện trên nguyên mẫu Filmbot thử nghiệm robot di động AGV");
        Match("pages", "RoboLab qua các con số", "/#lab-numbers", "", "", "",
            "Thống kê số liệu hoạt động thành viên phòng Lab");
        Match("pages", "Sản phẩm hoàn thành", "/Projects/Completed", "", "", "", "sản phẩm đã hoàn thành completed products");

        var ranked = hits.OrderByDescending(h => h.Score).ThenByDescending(h => h.Year).ThenByDescending(h => h.Date);
        return time.Apply(ranked, h => h.Date, h => h.Year, preserveOrder: !query.Newest);
    }

    private static string Excerpt(string source, string? word)
    {
        const int limit = 240;
        source = System.Text.RegularExpressions.Regex.Replace(source, @"\s+", " ").Trim();
        if (source.Length <= limit) return source;
        var index = word == null ? 0 : ContentChoices.SearchKey(source).IndexOf(word, StringComparison.Ordinal);
        var start = Math.Clamp(index - 75, 0, source.Length - limit);
        if (start > 0 && source.IndexOf(' ', start, 40) is var space && space >= 0) start = space + 1;
        var end = Math.Min(source.Length, start + limit);
        if (end < source.Length && source.LastIndexOf(' ', end, 40) is var last && last > start) end = last;
        return (start == 0 ? "" : "…") + source[start..end].Trim() + (end == source.Length ? "" : "…");
    }
}
