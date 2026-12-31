using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using web_robotics.Models;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge(RoboticsDataService data, IConfiguration configuration,
    IHttpContextAccessor? httpContext = null, ChatTopicFilter? topics = null, TranslationStore? translations = null,
    ChatCatalogRepairs? repairs = null)
{
    private readonly ChatTopicFilter _topics = topics ?? new(configuration);
    private readonly ClaimsPrincipal? _user = httpContext?.HttpContext?.User;
    private readonly string? _contactEmail = AccountMail.ValidEmail(configuration["LabContact:Email"]);
    private readonly bool _hasContactAddress = !string.IsNullOrWhiteSpace(configuration["LabContact:Address"]);

    // This service is scoped to one request. Reuse a consistent snapshot when
    // resolving references and ranking results, including new content added in the CMS.
    private List<ProjectItem>? _projects;
    private List<KnowledgeArticle>? _articles;
    private List<LabDocGuide>? _docs;
    private List<ResearchPublication>? _publications;
    private List<MagazineIssue>? _issues;
    private List<ProjectItem> Projects => _projects ??= data.GetProjects();
    private List<KnowledgeArticle> Articles => _articles ??= data.GetKnowledgeArticles();
    private List<LabDocGuide> Documents => _docs ??= data.GetLabDocs();
    private List<ResearchPublication> Publications => _publications ??= data.GetPublications();
    private List<MagazineIssue> Issues => _issues ??= data.GetPublishedIssues();

    internal enum Section { All, Projects, Blog, Docs, Research, Magazines }
    private sealed record Entry(Section Section, string Title, string Url, string Summary, string Keywords,
        string Details, string? Answer = null, string? Alias = null);

    private static readonly Regex Fillers = new(
        @"\b(du an|san pham|de tai|bai viet|blog tuan|tai lieu|bao cao|tai ve|tai o dau|bai bao|cong bo( khoa hoc)?|" +
        @"chinh sach|quy chuan|sop|(nguoi |ai )?phu trach( chinh)?( la ai)?|tac gia( la ai)?|cong nghe|thong so|cau hinh|phan cung|ky thuat|" +
        @"giai thich|huong dan|khai niem|noi dung|nguyen ly|hoat dong|chi tiet|lien quan|moi nhat|gan day|hien nay|noi bat|tat ca|" +
        @"what is|tell me about|how does|work|nhu the nao|ra sao|lam the nao de|lam sao de|" +
        @"(da )?hoan thanh|tien do|tinh trang|giai doan|danh sach|gioi thieu|tim hieu|thu vien|kien thuc|su dung|mo ta)\b",
        RegexOptions.NonBacktracking);
    private static readonly HashSet<string> StopWords = new(
        ("xin chao ban toi minh em cho hoi giup muon can biet tim them ve co la gi nao o dau " +
         "cua va voi trong cac nhung mot duoc khong the xem nay do no con nhu sao dang dung de lam " +
         "the does do has have are there it its for of about that one this which list show me please " +
         "lab robolab phong robot robotics projects project blog slide download publication tai doc").Split(' '));

    // The homepage uses both "RoboLab" and "Robotics Lab". Also accept "RobotLab".
    private static readonly Regex LabName = new(
        @"\brobo(?:t|tics)?[\s-]*lab\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    // Addressing "RoboLab ơi, ..." doesn't make the rest of the question about the Lab.
    private static readonly Regex Address = new(
        @"^\s*(?:(?:xin chào|xin chao|chào|chao|hey|hi)\s+)?(?:(?:phòng |phong )?(?:robolab(?:\s+ai)?|lab)|robot|phòng thí nghiệm|phong thi nghiem)(?:\s+(?:ơi|oi)\b[\s,:!]*|\s*[,!:]\s*)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static readonly Regex LabIntroduction = new(
        @"^(?:(?:cho (?:minh|toi|em) (?:hoi|biet)|(?:minh|toi|em) muon|xin hoi|hay) )?" +
        @"(?:(?:gioi thieu|tim hieu|thong tin|tong quan)(?: so luoc| ngan gon)?(?: cho minh)?(?: ve)? )?(?:robolab|phong lab|lab)" +
        @"(?: la gi| la j| (?:dang )?lam gi| nghien cuu gi| co (?:nhung )?gi| la noi nhu the nao)?(?: vay)?$",
        RegexOptions.NonBacktracking);

    internal IReadOnlyList<ChatTurn> FilterHistory(IReadOnlyList<ChatTurn> history) =>
        _topics.FilterHistory(history, (question, answer) =>
        {
            var query = NormalizeQuestion(question);
            return (query.Any(char.IsLetter) || query is [>= '1' and <= '4']) && (IsLabTopic(query) || WebsiteHelp(query, []) is { Mode: "browse" } ||
                MatchesPublicTopic(query, question) ||
                answer.References is { Length: > 0 } refs && PreviousItems(refs, query).Count > 0);
        });

    // Whole phrases only. In Vietnamese "ai" also means "who", so it cannot authorize a request.
    private bool IsLabTopic(string query) => _topics.Allows(query, false) || Has(query,
        "robolab", "robo lab", "lab", "robot", "robots", "robotics", "ro bot", "tu dong hoa", "automation",
        "agv", "amr", "filmbot", "oia", "tai tao 3d", "thuc te ao", "xe tu hanh", "drone", "uav",
        "slam", "lap ban do", "ros", "ros2", "middleware", "nav2", "lidar", "aruco", "apriltag",
        "cam bien", "sensor", "sensors", "dong hoc", "kinematics", "co dien tu", "manipulator",
        "pid", "plc", "servo", "bldc", "foc", "dong co", "vi dieu khien", "he thong nhung",
        "arduino", "esp32", "stm32", "iot", "mqtt", "tri tue nhan tao", "machine learning", "hoc may",
        "thi giac may tinh", "computer vision", "xu ly anh", "opencv", "yolo", "nhan dien vat the",
        "dieu khien chuyen dong", "tai tao khong gian 3d", "tu dong hoa cong nghiep", "machine vision",
        "cong nghe ai", "ung dung ai", "artificial intelligence") || query is "ai la gi" or "what is ai";

    internal const string ScopeReply = "Mình chỉ hỗ trợ các câu hỏi về RoboLab, robot và tự động hóa.";
    internal static ChatbotResponse OutOfScope() => new() { Mode = "out_of_scope", Reply = ScopeReply };

    public ChatbotResponse Search(string message, IReadOnlyList<ChatTurn> history, string? language = null)
    {
        English = PreferEnglish(message, history, language);
        var routes = TrialRoutes ?? repairs?.Current;
        if (routes is { Count: > 0 } && LiteralAnswer(message, routes) is { } verified)
            return Localize(verified);

        var response = SearchCore(message, history);
        // A visitor may arrive between the commit and the scan. Try the live,
        // exact title once, without learning anything from the visitor's text.
        if (TrialRoutes == null && repairs != null &&
            (response.Mode is "out_of_scope" or "clarify" || response.AllowGeneration ||
             response.Mode == "browse" && response.Sources.Count <= 1 &&
                LiteralPrefixes.Any(p => message.StartsWith(p.Prefix, StringComparison.OrdinalIgnoreCase))) &&
            LiteralAnswer(message, null) is { } immediate)
            return Localize(immediate);
        return Localize(response);
    }

    private ChatbotResponse SearchCore(string message, IReadOnlyList<ChatTurn> history)
    {
        var query = NormalizeQuestion(message);
        if (query is [>= '1' and <= '4'] && history.LastOrDefault()?.References is { Length: > 0 })
            query = "so " + query;
        // Standard numbers such as ISO 3691-4 can resemble arithmetic. Only
        // a resolved public title can supply a local answer for such a lookup.
        var lookup = ResolveTitle(query, message);
        if (!query.Any(char.IsLetter) || Has(query, "goat", "bong da", "football", "soccer", "ronaldo", "cr7", "messi") ||
            (lookup is not { Focus.Count: 1 } && (!IsLabTopic(query) || Has(query, "tinh", "bang may", "bang bao nhieu", "calculate", "what is")) &&
             Regex.IsMatch(message, @"\d\s*[-+*/×÷^−]\s*\d", RegexOptions.NonBacktracking)))
            return OutOfScope();

        if (SmallTalk(query) is { } greeting) return greeting;
        if (history.Count == 0 && _topics.IsFollowUp(query))
            return English && AsksProjectFact(query) ? AskWhich(Catalog(Section.Projects, ""), query) : OutOfScope();

        if (LabIntroduction.IsMatch(query) || query is "what is robolab" or "what does robolab do" or "tell me about robolab")
            return new()
            {
                Reply = English ? "RoboLab is a robotics and automation research lab. Its projects include an AGV for internal transport and Filmbot, an autonomous filming robot." : "RoboLab là phòng nghiên cứu về robot và tự động hóa. Nhóm ứng dụng trí tuệ nhân tạo và thị giác máy tính để phát triển các hệ thống như xe AGV vận chuyển nội bộ và robot quay phim tự hành Filmbot.",
                Sources = [new("Lĩnh vực nghiên cứu", "/#research-fields", "")],
                RelatedLinks = ["/#research-fields"],
                Suggestions = ["Các dự án của Lab", "Tài liệu phòng Lab"]
            };

        query = ContinueQuestion(query, history);
        if (lookup == null)
        {
            if (ProjectsByTechnology(query, history) is { } technology) return technology;
            if (ProjectDirectory(query) is { } directory) return directory;
            if (Statistics(query) is { } statistics) return statistics;
            if (WebsiteHelp(query, history) is { } help) return help;
            lookup = ResolveTitle(query, message, bare: true);
        }

        var section = GetSection(query);
        var terms = Terms(query, message);
        var inScope = IsLabTopic(query);
        var resolved = lookup ?? ResolveContext(query, history, section, terms);
        if (resolved.Question != null) return resolved.Question;
        section = resolved.Section;
        terms = resolved.Terms;
        inScope |= resolved.UsesHistory;
        var focus = resolved.Focus;
        if (focus.Count == 0 && !inScope && !terms.Any(term => term.Any(char.IsLetter)))
            return OutOfScope();

        // A published title can itself contain "So sánh", "compare" or "vs".
        var comparison = lookup == null && IsComparison(query);
        var explanation = section == Section.All && focus.Count == 0 && !comparison ? Explain(query) : null;
        if (explanation != null) terms = explanation.Value.Terms;
        var matches = focus.Count > 0 ? focus : Rank(section, query, terms, inScope);
        if (matches.Count == 0 && section == Section.Projects && !AsksProjectFact(query) &&
            (Has(query, "robolab", "lab") || ProjectProgress.IsMatch(query)))
            return Choose(true, Action.Projects, Action.Ongoing, Action.Completed, Action.Deployed);
        if (!inScope && matches.Count == 0) return OutOfScope();
        if (focus.Count > 1 && comparison)
            return Compare(focus, query);
        // A request for links is complete once we have ranked the public entries.
        // Re-sending the previous question to a generator can make it answer that instead.
        var listing = lookup == null && section is Section.Blog or Section.Research &&
            !Has(query, "giai thich", "tom tat", "noi dung", "tac gia", "phan tich", "chi tiet") &&
            (resolved.Subject != null && resolved.Subject.Section != section ||
             Has(query, "tim", "liet ke", "danh sach", "bai viet ve", "bai bao ve", "cong bo ve"));
        var response = new ChatbotResponse
        {
            // Exact catalog fields and document links should not be rewritten by a model.
            AllowGeneration = lookup == null && !listing && section != Section.Docs && !(section == Section.Projects && AsksProjectFact(query)) &&
                !(resolved.UsesHistory && Position(query) != 0 && matches.Count == 1 && Terms(Ordinal.Replace(query, ""), message).Length == 0) &&
                (section == Section.All || matches.Count > 0),
            UsesHistory = resolved.UsesHistory,
            Sources = matches.Select(item => new ChatSource(Plain(item.Title, 160), item.Url,
                Plain($"{item.Summary} {item.Details}", 600))).ToList(),
            RelatedLinks = matches.Select(item => item.Url).Distinct().ToList(),
            Suggestions = ["Các dự án", "Kiến thức", "Tài liệu phòng Lab"]
        };
        if (explanation != null)
        {
            response.Reply = explanation.Value.Reply;
            return response;
        }
        if (comparison && focus.Count < 2)
        {
            response.Reply = "Mình chưa xác định đủ hai đối tượng để so sánh. Bạn cho mình tên hai dự án hoặc công nghệ cụ thể nhé.";
            if (section == Section.Projects || focus.Count > 0)
                return new() { Mode = "clarify", Reply = response.Reply };
            return response;
        }
        if (matches.Count == 0)
        {
            var label = section switch
            {
                Section.Projects => "dự án",
                Section.Blog => "bài viết",
                Section.Docs => "tài liệu",
                Section.Research => "công bố khoa học",
                _ => "thông tin"
            };
            response.Reply = English ? "I couldn’t find a matching public record. Could you give me the project name or a more specific keyword?" : $"Mình chưa tìm thấy {label} phù hợp trên RoboLab. Bạn có thể cho mình tên dự án hoặc một từ khóa cụ thể hơn không?";
            return response;
        }

        var first = matches[0];
        if (listing)
        {
            response.Mode = "browse";
            var label = section == Section.Blog ? "bài viết" : "công bố khoa học";
            var about = resolved.Subject == null ? "" : $" đến **{Plain(resolved.Subject.Title, 140)}**";
            response.Reply = English ? (section == Section.Blog ? "Here are the related articles." : "Here are the related publications.") : $"Bạn có thể xem các {label} liên quan{about} dưới đây.";
        }
        else if (lookup != null || first.Section == Section.Projects && (terms.Length > 0 || focus.Count > 0))
        {
            var title = response.Sources[0].Title;
            var heading = Display(title);
            if (lookup != null && heading != title) heading = $"{title} ({heading})";
            var excerpt = first.Answer == null ? response.Sources[0].Excerpt : Plain(Display(first.Answer), 450);
            response.Reply = $"{heading}\n{excerpt}".Trim();
            if (first.Section == Section.Projects)
                response.Suggestions = ["Tài liệu của dự án này", "Bài viết về dự án này", "Các dự án"];
        }
        else if (first.Section == Section.Docs)
        {
            response.Reply = "Chọn tài liệu bên dưới, sau đó chọn **Xem trước** nếu có hoặc **Tải về** để lưu tệp gốc.";
        }
        else if (first.Section == Section.Blog && (matches.Count == 1 || Has(query, "giai thich", "chi tiet")))
        {
            response.Reply = $"{Display(response.Sources[0].Title)}\n{response.Sources[0].Excerpt}";
        }
        else
        {
            response.Reply = string.Join("\n\n", matches.Select(item => $"{Plain(Display(item.Title), 160)}\n{Plain(Display(item.Summary), 180)}"));
        }
        return response;
    }

    private ChatbotResponse? Browse(string name)
    {
        return name switch
        {
            "kien thuc" or "bai kien thuc" or "bai viet" or "blog" or "blog tuan" or "knowledge" or "articles" or "latest posts" =>
                Links("Các bài viết mới nhất trong mục Kiến thức của RoboLab", "Xem tất cả bài viết", "/Knowledge", Section.Blog),
            "du an" => ProjectDirectory(name),
            "tai lieu" or "docs" or "documents" or "resources" or "lab resources" =>
                Links("Tài liệu của RoboLab", "Xem tất cả tài liệu", "/Docs", Section.Docs),
            "nghien cuu" or "cong trinh nghien cuu" or "cong bo" or "cong bo khoa hoc" or "bai bao" or "research" or "publications" =>
                Links("Các công bố khoa học mới nhất của RoboLab", "Xem tất cả công bố", "/Research", Section.Research),
            "tap chi" or "so tap chi" or "magazine" or "magazines" =>
                Links("Các số tạp chí mới nhất của RoboLab", "Xem tất cả số tạp chí", "/tap-chi", Section.Magazines),
            "trang chu" or "home" => Links("Bạn có thể xem tổng quan về RoboLab tại trang chủ.", "Trang chủ", "/"),
            "linh vuc nghien cuu" or "huong nghien cuu" or "nghien cuu linh vuc" or "research fields" =>
                Links(English ? "RoboLab researches mobile robots, computer vision, artificial intelligence, industrial automation, embedded systems, 3D reconstruction and motion control." : "RoboLab nghiên cứu robot tự hành, thị giác máy tính, trí tuệ nhân tạo, tự động hóa công nghiệp, hệ thống nhúng, tái tạo không gian 3D và điều khiển chuyển động.", "Lĩnh vực nghiên cứu", "/#research-fields"),
            "tim kiem" or "search" => Links("Nhập từ khóa để tìm dự án, bài viết, công bố hoặc tài liệu của RoboLab.", "Tìm kiếm", "/Search"),
            _ => null
        };
    }

    private ChatbotResponse Links(string intro, string label, string url, Section? section = null,
        IEnumerable<Entry>? entries = null, int limit = 3)
    {
        var response = new ChatbotResponse { Mode = "browse", Reply = intro };
        if (section.HasValue) entries = Catalog(section.Value, "");
        if (entries != null)
        {
            response.Sources = entries.Take(limit)
                .Select(item => new ChatSource(Plain(item.Title, 160), item.Url, "")).ToList();
            if (response.Sources.Count == 0)
                response.Reply = "Mục này chưa có nội dung công khai. Bạn có thể mở trang để kiểm tra sau.";
        }
        response.Sources.Add(new ChatSource(label, url, ""));
        response.RelatedLinks = response.Sources.Select(item => item.Url).ToList();
        return response;
    }

    private static string ProjectUrl(ProjectItem project) => "/Projects/Detail/" + Uri.EscapeDataString(project.Slug);

    // Read only public catalog fields. RoboticsDataService keeps the published article filter in place.
    private IEnumerable<Entry> Catalog(Section section, string query, IEnumerable<ProjectItem>? projectOrder = null)
    {
        if (section is Section.All or Section.Projects)
        {
            foreach (var p in projectOrder ?? Projects)
            {
                if (Has(query, "hoan thanh") && !Has(query, "hoan thanh chua", "hoan thanh khong") && !p.IsCompletedProduct) continue;
                if (Has(query, "dang nghien cuu") && Normalize(p.Status) != "dang nghien cuu") continue;
                var lead = string.IsNullOrWhiteSpace(p.LeadResearcher) ? "" :
                    T($"{p.LeadResearcher} phụ trách chính.", $"{p.LeadResearcher} leads the project.");
                var tech = string.IsNullOrWhiteSpace(p.TechStack) ? "" :
                    T($"Dự án sử dụng {p.TechStack}.", $"The project uses {p.TechStack}.");
                var status = string.IsNullOrWhiteSpace(p.Status) ? "" : p.Year > 0 ? $"{Display(p.Status)} ({p.Year})." : Display(p.Status);
                var summary = string.IsNullOrWhiteSpace(p.ShortDescription)
                    ? Plain(MarkdownContentHelper.SearchText(LabProjectContent.VisibleDescription(p) ?? ""), 320)
                    : Display(p.ShortDescription);
                var answer = AsksLead(query) ? lead
                    : RequestsDeployment(query) ? (status + T(" Hồ sơ công khai chưa xác nhận việc đưa dự án vào vận hành thực tế.", " Real-world deployment has not been confirmed.")).Trim()
                    : Has(query, "thong so", "cau hinh", "phan cung") ? Display(p.Specifications)
                    : Has(query, "cong nghe", "tech stack") ? tech
                    : Has(query, "tinh trang", "tien do", "giai doan", "trang thai", "hoan thanh chua", "hoan thanh khong") ? status
                    : Has(query, "hoat dong", "nguyen ly", "de lam gi", "la gi", "what is", "how does", "used for") ? summary
                    : null;
                if (answer != null && string.IsNullOrWhiteSpace(answer))
                    answer = "Hồ sơ công khai của dự án chưa ghi thông tin này.";
                yield return new(Section.Projects, p.Title, ProjectUrl(p),
                    summary, $"{p.Slug} {p.Category} {ContentChoices.Domain(p.Category)} {p.Year}", $"{status} {lead} {tech} {Display(p.Specifications)}", answer);
            }
        }
        if (section is Section.All or Section.Blog)
        {
            foreach (var a in Articles)
            {
                if (RoboticsDataService.IsExample(a)) continue;
                var intro = a.ContentMarkdown.Split('\n', 4, StringSplitOptions.TrimEntries)
                    .FirstOrDefault(line => line.Length > 0 && char.IsLetterOrDigit(line[0]));
                var summary = Display(a.Summary);
                var excerpt = English && summary != a.Summary ? "" : Plain(intro, 350);
                yield return new(Section.Blog, a.Title, $"/Knowledge/Detail/{Uri.EscapeDataString(a.Slug)}",
                    summary, $"{a.Category} {string.Join(' ', a.Tags)}", $"{a.Author} {a.PublishedDate}. {excerpt}");
            }
        }
        if (section is Section.All or Section.Docs)
        {
            foreach (var d in Documents)
            {
                var labels = Normalize($"{d.Title} {d.Category}");
                if (Has(query, "sop", "quy chuan", "chinh sach") && !Has(labels, "sop", "quy chuan", "chinh sach")) continue;
                if (Has(query, "slide", "bao cao") &&
                    !(Has(query, "slide") && Has(labels, "slide", "pptx")) &&
                    !(Has(query, "bao cao") && Has(labels, "bao cao"))) continue;
                yield return new(Section.Docs, d.Title, $"/Docs#doc-{d.Id}", Display(d.Description), d.Category, $"{d.Version} {Display(d.TargetAudience)}");
            }
        }
        if (section is Section.All or Section.Research)
        {
            foreach (var r in Publications)
                yield return new(Section.Research, r.Title, $"/Research#paper-{r.Id}",
                    $"{r.Authors} ({r.Year}). {r.JournalOrConference}.", $"{r.Category} {r.Doi}", Display(r.Abstract));
        }
        if (section is Section.All or Section.Magazines)
        {
            foreach (var issue in Issues)
                yield return new(Section.Magazines, $"Số {issue.Number} · {issue.Name}", $"/tap-chi/{issue.Id}",
                    Display(issue.Topic), $"issue {issue.Number}", Plain(Display(issue.Introduction), 360), Alias: issue.Name);
        }
    }

    private bool MatchesPublicTopic(string query, string original)
    {
        var terms = Terms(query, original);
        return terms.Length > 0 && Catalog(GetSection(query), query)
            .Any(entry => Score(entry, query, terms, allowPartialMatch: false) > 0);
    }

    private static int Score(Entry entry, string query, string[] terms, bool allowPartialMatch)
    {
        var title = Normalize(entry.Title);
        if (title.Length > 0 && Has(query, title)) return 1000;
        if (terms.Length == 0) return 0;
        var tags = Normalize(entry.Keywords);
        if (!allowPartialMatch)
        {
            // Learn new subjects from published titles and tags only. Never authorize
            // a question from scattered matches in descriptions or previous answers.
            var topic = string.Join(' ', terms);
            if (topic.Length < 3 || !topic.Any(char.IsLetter)) return 0;
            if (Has(tags, topic)) return 4;
            if (!Has(title, topic)) return 0;
            var distinctive = terms.Length > 1 || topic.Length >= 5 ||
                entry.Title.Contains(topic.ToUpperInvariant(), StringComparison.Ordinal);
            return distinctive ? 8 : 0;
        }
        var body = Normalize(Plain($"{entry.Summary} {entry.Details}", 1000));
        var score = 0;
        var hits = 0;
        foreach (var term in terms)
        {
            var weight = Has(title, term) ? 8 : Has(tags, term) ? 4 : Has(body, term) ? 2 : 0;
            if (weight > 0) hits++;
            score += weight;
        }
        // A single shared word in a longer question is usually incidental.
        if (hits * 2 < terms.Length || (hits < terms.Length && score == hits * 2)) return 0;
        return entry.Section switch
        {
            Section.Projects => score + 2,
            Section.Docs => score / 2,
            _ => score
        };
    }

    private static Section GetSection(string query)
    {
        if (Has(query, "tap chi", "magazine", "magazines")) return Section.Magazines;
        if (Has(query, "bai bao", "cong bo", "ieee", "ma doi", "publication", "publications", "paper", "papers")) return Section.Research;
        if (Has(query, "blog", "bai viet", "kien thuc", "noi dung", "article", "articles")) return Section.Blog;
        if (Has(query, "tai lieu", "bao cao", "slide", "download", "tai ve", "tai o dau", "chinh sach", "quy chuan", "sop", "document", "documents", "docs", "pptx", "docx")) return Section.Docs;
        if (Has(query, "du an", "san pham", "de tai", "projects", "project") || AsksLead(query)) return Section.Projects;
        return Section.All;
    }

    private (string Reply, string[] Terms)? Explain(string query)
    {
        if (query is "what is ai" or "ai la gi" or "what is artificial intelligence" or "tri tue nhan tao la gi")
            return (T("Trí tuệ nhân tạo (AI) giúp máy thực hiện các tác vụ như nhận diện vật thể hoặc dự đoán từ dữ liệu.",
                "Artificial intelligence (AI) enables machines to perform tasks such as detecting objects or making predictions from data."), ["ai"]);
        if (Has(query, "slam", "lap ban do"))
            return (English ? "SLAM stands for simultaneous localization and mapping. A robot uses sensor observations to build a map and estimate its position in that map. Recognizing a previously visited place helps correct accumulated errors." : "SLAM giúp robot vừa dựng bản đồ vừa ước lượng vị trí trên bản đồ đó. Robot đối chiếu dữ liệu cảm biến mới với những gì đã quan sát. Khi nhận ra một nơi từng đi qua, nó có thể hiệu chỉnh sai số tích lũy trên quãng đường đã đi.", ["slam"]);
        if (Has(query, "ros2", "middleware"))
            return (English ? "ROS 2 is a robotics middleware framework. Nodes exchange data over topics and use services or actions to request work. Quality of service settings control reliability and how much data to keep." : "ROS 2 cho phép các mô-đun robot tìm thấy nhau và trao đổi dữ liệu mà không cần roscore như ROS 1. Với QoS, bạn có thể ưu tiên dữ liệu cảm biến mới nhất hoặc yêu cầu truyền tin cậy cho từng kênh.", ["ros2"]);
        if (Has(query, "foc", "bldc"))
            return (English ? "Field-oriented control (FOC) transforms three-phase currents into a rotating reference frame so the motor controller can regulate torque and flux separately." : "FOC là phương pháp điều khiển định hướng từ trường. Bộ điều khiển biến đổi dòng điện ba pha sang hai thành phần trên hệ trục quay theo rôto. Nhờ đó có thể điều chỉnh riêng từ thông và mô-men của động cơ.", ["foc", "bldc"]);
        if (Has(query, "dong hoc", "kinematics"))
            return (English ? "Forward kinematics computes the tool pose from the joint values. Inverse kinematics finds joint values for a target pose, which can have several solutions or be out of reach." : "Động học thuận tính vị trí và hướng của đầu công tác từ thông số các khớp. Động học nghịch tìm các giá trị khớp để đạt vị trí và hướng mong muốn. Một tư thế có thể có nhiều nghiệm hoặc nằm ngoài tầm với.", ["dong hoc", "kinematics"]);
        return null;
    }

    private static string[] Terms(string query, string original)
    {
        var askingWho = Has(query, "phu trach", "tac gia") && !original.Contains("AI", StringComparison.Ordinal);
        return Fillers.Replace(query, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length > 1 && !StopWords.Contains(word) && !(askingWho && word == "ai"))
            .Distinct().Take(16).ToArray();
    }

    internal static ChatbotResponse? SmallTalk(string query)
    {
        if (query is "xin chao" or "xin chao ban" or "chao" or "chao ban" or "hello" or "hi" or "help" or "tro giup" or "ban co the lam gi" or "ban la ai")
            return new()
            {
                Reply = "Chào bạn! Mình có thể tìm dự án, bài viết, tài liệu và công bố của RoboLab. Bạn muốn tìm hiểu chủ đề nào?",
                Suggestions = ["Các dự án của Lab", "Bài viết mới nhất", "Tài liệu phòng Lab"]
            };
        if (query is "cam on" or "cam on ban" or "thanks")
            return new() { Reply = "Rất vui được giúp bạn!", Suggestions = ["Các dự án", "Kiến thức"] };
        return null;
    }

    internal static bool Has(string text, params string[] phrases)
    {
        var padded = $" {text} ";
        return phrases.Any(phrase => padded.Contains($" {phrase} ", StringComparison.Ordinal));
    }

    internal static string Normalize(string value) => NormalizePhrases(FoldText(value));

    private static string NormalizePhrases(string text) =>
        text.Replace("ros 2", "ros2").Replace("xe quay phim tu hanh", "filmbot");

    private static string FoldText(string value)
    {
        var buffer = new StringBuilder();
        foreach (var c in value.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) buffer.Append(c == 'đ' ? 'd' : c);
            else if (buffer.Length > 0 && buffer[^1] != ' ') buffer.Append(' ');
        }
        return buffer.ToString().Trim();
    }

    private static string Plain(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var text = Regex.Replace(value, @"\s+", " ").Trim();
        if (text.Length <= max) return text;
        var end = char.IsHighSurrogate(text[max - 2]) ? max - 2 : max - 1;
        return text[..end].TrimEnd() + "…";
    }
}
