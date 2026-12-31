namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    internal const string EnglishScope = "I can only help with questions about RoboLab, robotics and automation.";
    internal bool English { get; private set; }
    private Dictionary<string, string> _cachedEnglish = [];
    private readonly HashSet<Section> _preparedSections = [];

    // Acronyms, numbers and project names are language-neutral. Prefer the
    // user's current wording, then the conversation, then the interface.
    internal static bool PreferEnglish(string message, IReadOnlyList<ChatTurn> history, string? hint)
    {
        static bool? Detect(string text)
        {
            var q = Normalize(text);
            if (q.StartsWith("details of ", StringComparison.Ordinal)) return true;
            if (q.StartsWith("chi tiet ", StringComparison.Ordinal)) return false;
            if (Has(q, "xem trang web", "xem web", "xem website") && Has(q, "bang tieng anh")) return false;
            if (Has(q, "view the site", "view the website", "view this site", "view this website",
                "read the site", "read the website") && Has(q, "in vietnamese")) return true;
            if (Has(q, "in english", "bang tieng anh") || q.StartsWith("tell me more about the project ", StringComparison.Ordinal) ||
                q.StartsWith("explain the article ", StringComparison.Ordinal)) return true;
            // Short questions such as "wed j v" can switch languages mid-thread.
            if (Has(q, "gi", "j") && IntroductionVi.IsMatch(SiteWording(q))) return false;
            if (Has(q, "in vietnamese", "bang tieng viet", "du an", "da nao", "dung", "nao", "la gi", "phu trach", "cho minh",
                "co", "khong", "bao nhieu", "thong so", "trang thai", "tien do", "tai lieu", "tom tat", "cong nghe",
                "ai lam", "ds", "bn", "xin chao", "chao", "cam on", "tui", "cai", "thu hai", "thu ba", "nghien cuu",
                "dang nhap", "dang xuat", "dang ky", "dang ki", "mat khau", "tai khoan", "ho so", "doi avatar",
                "binh luan", "cmt", "bl", "che do", "ngon ngu", "lam sao", "cach", "huong dan", "doi mk", "ntn",
                "day la", "trang nay", "trang web", "web nay", "website nay", "wed nay", "gioi thieu")) return false;
            if (text.Any(c => c > 127 && char.IsLetter(c)) && !Has(q, "what", "how", "who", "which", "specs", "lead", "status", "tech", "docs", "articles", "details", "project")) return false;
            if (Has(q, "what", "whats", "who", "how", "where", "which", "when", "why", "is", "are", "does", "can", "do you", "do i",
                "give", "show", "list", "find", "explain", "tell", "hello", "hey", "hi", "help", "thanks", "thank", "thx",
                "use", "uses", "using", "navigate", "website guide", "site guide", "get started", "this site", "this website",
                "project", "projects", "proj", "projs", "pj", "pjs", "specs", "spec", "specifications",
                "lead", "leads", "leader", "hardware", "status", "tech", "technologies", "technology", "details", "more", "any", "count", "number of", "weather", "join", "hours", "location", "address", "members", "facilities", "team", "fields", "complete",
                "first", "second", "third", "fourth", "last", "1st", "2nd", "3rd", "4th", "compare", "about",
                "articles", "publications", "research", "magazine", "magazines", "resources", "documents", "docs", "contact",
                "register", "login", "sign", "account", "password", "profile", "search", "home", "knowledge", "posts",
                "logout", "log in", "log out", "signup", "username", "change avatar", "comment", "comments", "reply",
                "replies", "withdraw", "article", "post", "dark mode", "light mode", "theme", "language", "languages",
                "new chat", "chat history", "copy doi", "download", "preview", "filter", "filters", "menu help",
                "bookmarks", "bookmark", "getting started", "report a bug", "send feedback", "contact support", "admin panel",
                "artificial intelligence", "english", "ongoing", "completed", "deployment", "collaborate", "transfer")) return true;
            if (Has(q, "da", "tl", "bv", "kt", "sp", "nckh", "sd", "con", "gi", "doi")) return false;
            return null;
        }
        return Detect(message) ?? history.Reverse().Where(turn => turn.Role == "user").Select(turn => Detect(turn.Text))
            .FirstOrDefault(language => language.HasValue) ?? hint == "en";
    }

    internal async Task PrepareEnglishAsync(string message, IReadOnlyList<ChatTurn> history, string? language, CancellationToken token)
    {
        if (translations == null || !PreferEnglish(message, history, language)) return;
        var question = SiteWording(NormalizeQuestion(message));
        if (SmallTalk(question) != null || IsSiteIntroduction(question) || IsSiteGuide(question)) return;
        // Reuse the same translations prepared on publication. Only read the
        // requested collection for direct lookups. No translation API is called.
        var section = GetSection(question);
        // Several questions share one scope during a catalog scan.
        if (_preparedSections.Contains(section)) return;
        IEnumerable<string> source = section switch
        {
            Section.Blog => Articles.SelectMany(a => new[] { a.Title, a.Summary }),
            Section.Docs => Documents.SelectMany(d => new[] { d.Title, d.Description, d.TargetAudience }),
            Section.Research => Publications.SelectMany(p => new[] { p.Title, p.Abstract }),
            Section.Magazines => Issues.SelectMany(i => new[] { i.Name, i.Topic, i.Introduction }),
            _ => Projects.SelectMany(p => new[] { p.Title, p.ShortDescription, p.Specifications })
        };
        var fields = source
            .Where(s => !string.IsNullOrWhiteSpace(s) && !translations.Catalog.ContainsKey(s) && s.Any(c => c > 127))
            .Distinct().ToArray();
        if (fields.Length > 0)
            foreach (var (key, value) in await translations.ReadAsync(fields, token))
                _cachedEnglish[key] = value;
        _preparedSections.Add(section);
    }

    private string T(string vi, string en) => English ? en : vi;

    private string Display(string text)
    {
        if (!English) return text;
        if (translations?.Catalog.TryGetValue(text, out var translated) == true) return translated;
        if (_cachedEnglish.TryGetValue(text, out var saved)) return saved;
        return text switch
        {
            ScopeReply => EnglishScope,
            "Chào bạn! Mình có thể tìm dự án, bài viết, tài liệu và công bố của RoboLab. Bạn muốn tìm hiểu chủ đề nào?" =>
                "Hi! I can help you find RoboLab projects, articles, documents and publications. What would you like to explore?",
            "Rất vui được giúp bạn!" => "You're welcome!",
            "Bạn đang hỏi về mục nào?" => "Which item do you mean?",
            "Bạn có thể cho mình tên dự án hoặc bài viết cụ thể không?" => "Which project or article do you mean?",
            "Bạn muốn thực hiện thao tác nào?" => "What would you like to do?",
            "Các dự án của Lab" or "Các dự án" or "Dự án" => "Projects",
            "Bài viết mới nhất" => "Latest posts",
            "Kiến thức" => "Knowledge",
            "Tài liệu phòng Lab" or "Tài liệu" => "Lab resources",
            "Tài liệu của dự án này" => "Docs for this project",
            "Bài viết về dự án này" => "Articles about this project",
            "Đang nghiên cứu" => "In research",
            "Hoàn thành" or "Đã hoàn thành" => "Completed",
            "Xem tất cả dự án" => "View all projects",
            "Xem dự án đang nghiên cứu" => "View ongoing projects",
            "Sản phẩm hoàn thành" => "Completed products",
            "Các sản phẩm đã hoàn thành của RoboLab" => "Completed RoboLab products",
            "Các dự án đang nghiên cứu của RoboLab" => "Ongoing RoboLab projects",
            "Một số dự án của RoboLab" => "RoboLab projects",
            "RoboLab chưa công bố thông tin xác nhận dự án nào đã được đưa vào vận hành thực tế." => "RoboLab has not confirmed any real-world deployments.",
            "RoboLab chưa có sản phẩm hoàn thành phù hợp trong danh mục công khai." => "No completed products match your request.",
            "Chưa có dự án phù hợp trong danh mục công khai của RoboLab." => "No public projects match your request.",
            "RoboLab qua các con số" => "RoboLab in numbers",
            "Các bài viết mới nhất trong mục Kiến thức của RoboLab" => "Latest articles from RoboLab",
            "Các công bố khoa học mới nhất của RoboLab" => "Latest RoboLab publications",
            "Các số tạp chí mới nhất của RoboLab" => "Latest issues of RoboLab magazine",
            "Tài liệu của RoboLab" => "RoboLab resources",
            "Xem tất cả tài liệu" => "View all resources",
            "Xem tất cả số tạp chí" => "View all issues",
            "Xem tất cả bài viết" => "View all articles",
            "Xem tất cả công bố" => "View all publications",
            "Mục này chưa có nội dung công khai. Bạn có thể mở trang để kiểm tra sau." => "Nothing has been published here yet.",
            "Trang chủ" => "Home",
            "Bên trong RoboLab" => "Inside RoboLab",
            "Bạn có thể xem tổng quan về RoboLab tại trang chủ." => "Visit the homepage for an overview of RoboLab.",
            "Tìm kiếm" => "Search",
            "Nhập từ khóa để tìm dự án, bài viết, công bố hoặc tài liệu của RoboLab." => "Enter keywords to find RoboLab projects, articles, publications or documents.",
            "Tạp chí" => "Magazine",
            "Liên hệ và hợp tác" => "Contact and collaboration",
            "Mở trang quản trị" => "Open administration",
            "Thêm dự án" => "Add project",
            "Dự án chờ duyệt" => "Projects awaiting review",
            "Viết bài mới" or "Viết bài giới thiệu" => "Write an article",
            "Hồ sơ công khai của dự án chưa ghi thông tin này." => "The public project record does not specify this.",
            "Chọn tài liệu bên dưới, sau đó chọn **Xem trước** nếu có hoặc **Tải về** để lưu tệp gốc." =>
                "Choose a document below. Select **Preview** if available or **Download** to save the original file.",
            "Mình chưa xác định đủ hai đối tượng để so sánh. Bạn cho mình tên hai dự án hoặc công nghệ cụ thể nhé." =>
                "Which two projects or technologies would you like to compare?",
            "trí tuệ nhân tạo" => "artificial intelligence",
            "học máy" => "machine learning",
            "học sâu" => "deep learning",
            _ => ActionLabels.TryGetValue(Normalize(text), out var action) ? EnglishLabel(action) : text
        };
    }

    internal ChatbotResponse Localize(ChatbotResponse response)
    {
        if (!English) return response;
        response.Reply = Display(response.Reply);
        response.Suggestions = response.Suggestions.Select(Display).ToList();
        response.Sources = response.Sources.Select(s => s with { Title = Display(s.Title) }).ToList();
        return response;
    }
}
