using System.Text.RegularExpressions;
using web_robotics.Data;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    // Remove conversational wording for navigation only. Keep the full subject for
    // catalog search, so a request for a particular project won't list all projects.
    private static readonly Regex NavigationWords = new(
        @"\b(lam (the nao|sao|cach nao)( de)?|nhu the nao|bang cach nao|o dau|the nao|ra sao|duoc khong|co gi|" +
        @"minh (muon( biet)?|can|hoi|biet|xem|xin)|vui long|xin hoi|huong dan|ben (minh|ban)|" +
        @"(cua )?(phong )?(robolab|lab)|tren (trang )?(web|website)|danh sach|tat ca|moi nhat|hien co|" +
        @"hien nay|hien tai|co|nhung|cac|nao|gi|vay|mo|vao|xem them|xem|muc|liet ke|gioi thieu|cach)\b",
        RegexOptions.NonBacktracking);

    // These describe how a list is requested. Strip them only for navigation,
    // never when checking scope, retrieving a title, or deciding write permissions.
    private static readonly Regex ListWording = new(
        @"\b((?:ban |minh )?co the|cho xem|(?:ke )?cho minh( xin| biet| nghe)?|giup minh|hay|vui long|(?:minh )?xin|ke ten|ke ra|goi y|de xuat|" +
        @"neu (ra )?vi du|vi du ve|dua ra|(?:mot|1) (so|vai|it)|vai|tieu bieu|noi bat|gan day|" +
        @"(can you )?(show|give|list)( me)?|some|a few|please)\b", RegexOptions.NonBacktracking);

    // Strip directions only when looking up a menu destination. Terms such
    // as "page" and "open" must remain available for technical searches.
    private static readonly Regex PageDirections = new(
        @"\b(?:where (?:is|are|can i|do i)|how (?:can i|do i|to)|i (?:want|need) to|go (?:back )?to|take me to|" +
        @"find|access|see|visit|open|browse|view|read|the|your|all|latest|page|section|on this site|" +
        @"nam o dau|nam|trang|tro ve|quay lai|doc|tim|tai day)\b",
        RegexOptions.NonBacktracking);

    private static string NavigationSubject(string query)
    {
        var words = ListWording.Replace(query, " ");
        var subject = string.Join(' ', NavigationWords.Replace(words, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        const string questionEnding = " khong";
        if (subject.EndsWith(questionEnding, StringComparison.Ordinal) && Has(query, "co the", "minh xem"))
            subject = subject[..^questionEnding.Length];
        return subject.StartsWith("tim ", StringComparison.Ordinal) && subject != "tim kiem" ? subject[4..] : subject;
    }

    // Resolve an action independently of a title search. Choices are also the
    // complete vocabulary available to the model on low-confidence requests.
    private enum Action
    {
        Projects, Ongoing, Completed, Deployed, Create, Review, Edit, Transfer, Contact, Collaborate, Articles, Write,
        Documents, Read, AddDocument, ReadMagazine, Login, Register, Reset, Profile, Fields
    }

    private static string Label(Action action) => action switch
    {
        Action.Projects => "Xem các dự án",
        Action.Ongoing => "Dự án đang nghiên cứu",
        Action.Completed => "Sản phẩm đã hoàn thành",
        Action.Deployed => "Dự án đã triển khai thực tế",
        Action.Create => "Đăng dự án mới",
        Action.Review => "Duyệt dự án",
        Action.Edit => "Chỉnh sửa dự án",
        Action.Transfer => "Liên hệ chuyển giao dự án",
        Action.Contact => "Liên hệ RoboLab",
        Action.Collaborate => "Hợp tác nghiên cứu",
        Action.Articles => "Xem bài viết",
        Action.Write => "Đăng bài viết",
        Action.Documents => "Xem tài liệu",
        Action.Read => "Xem trước và tải tài liệu",
        Action.AddDocument => "Thêm tài liệu",
        Action.ReadMagazine => "Đọc tạp chí",
        Action.Login => "Đăng nhập",
        Action.Register => "Đăng ký tài khoản",
        Action.Reset => "Quên mật khẩu",
        Action.Profile => "Chỉnh sửa hồ sơ",
        Action.Fields => "Lĩnh vực nghiên cứu",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private static string EnglishLabel(Action action) => action switch
    {
        Action.Projects => "View projects",
        Action.Ongoing => "Ongoing projects",
        Action.Completed => "Completed projects",
        Action.Deployed => "Deployed projects",
        Action.Create => "Post a project",
        Action.Review => "Approve a project",
        Action.Edit => "Edit a project",
        Action.Transfer => "Request a project transfer",
        Action.Contact => "Contact RoboLab",
        Action.Collaborate => "Research collaboration",
        Action.Articles => "View articles",
        Action.Write => "Write an article",
        Action.Documents => "View documents",
        Action.Read => "Preview and download documents",
        Action.AddDocument => "Add a document",
        Action.ReadMagazine => "Read the magazine",
        Action.Login => "Sign in",
        Action.Register => "Create an account",
        Action.Reset => "Forgot password",
        Action.Profile => "Edit profile",
        Action.Fields => "Research fields",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private ChatbotResponse Answer(Action action) => action switch
    {
        Action.Projects => Browse("du an")!,
        Action.Ongoing or Action.Completed or Action.Deployed => ProjectDirectory(Normalize(Label(action)))!,
        Action.Articles => Browse("kien thuc")!,
        Action.Documents => Browse("tai lieu")!,
        Action.Fields => Browse("linh vuc nghien cuu")!,
        Action.Create => ProjectPublishingHelp(false),
        Action.Review => ProjectPublishingHelp(true),
        Action.Edit => EditorHelp("projects", "Dự án",
            English ? "Open **Projects**, select **Edit**, then **Save draft**. Changes appear after approval." : "Mở **Dự án**, chọn **Sửa** ở dự án cần cập nhật rồi **Lưu bản nháp**. Thay đổi chỉ hiển thị sau khi được duyệt.", false),
        Action.AddDocument => EditorHelp("documents", "Tài liệu",
            English ? "Open **Documents**, select **Add a document**, enter the title and file URL, then save." : "Chọn **Tài liệu** → **Thêm tài liệu**, nhập tên và đường dẫn tải hoặc xem rồi lưu tài liệu.", true),
        Action.Transfer => ContactHelp(true, false),
        Action.Contact => ContactHelp(false, false),
        Action.Collaborate => ContactHelp(false, true),
        Action.Write => _user?.Identity?.IsAuthenticated == true && !_user.CanWriteArticle()
            ? new() { Mode = "browse", Reply = English ? "Your account cannot write articles. Ask an administrator for access to Knowledge." : "Tài khoản của bạn chưa có quyền viết bài. Hãy nhờ quản trị viên cấp quyền biên tập mục **Kiến thức**." }
            : Links(English ? (_user?.Identity?.IsAuthenticated == true ? "Select" : "Sign in and select") +
                " **Write an article** to submit your draft. Member articles appear in Knowledge after approval." :
                (_user?.Identity?.IsAuthenticated == true ? "Chọn" : "Đăng nhập rồi chọn") +
                " **Viết bài mới** để soạn và gửi bài. Bài của thành viên sẽ xuất hiện trong mục Kiến thức sau khi được duyệt.",
                "Viết bài mới", "/tai-khoan/chia-se-kien-thuc"),
        Action.Login or Action.Register or Action.Reset or Action.Profile => AccountSteps(action),
        Action.Read => Links(English ? "Open **Documents** and select **Preview** or **Download**. Preview requires a local PDF, including a PDF copy for Word or PowerPoint. If it is missing, use the download link when available." : "Vào **Tài liệu**, chọn **Xem trước** hoặc **Tải về**. Trang chỉ xem trước được khi có bản PDF trên máy chủ, kể cả với tệp Word hoặc PowerPoint. Nếu thiếu bản xem trước, dùng liên kết tải về nếu có.",
            "Tài liệu phòng Lab", "/Docs"),
        Action.ReadMagazine => Links(English ? "Open an issue and use the **Table of contents** to jump to an article. Choose **Full screen** if supported or download the complete PDF." : "Mở số tạp chí bạn muốn đọc. Chọn **Mục lục** để tìm bài, **Đọc toàn màn hình** nếu thiết bị hỗ trợ hoặc **Tải toàn bộ PDF** để lưu cả số.",
            "Tạp chí", "/tap-chi"),
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private ChatbotResponse EditorHelp(string module, string title, string steps, bool create)
    {
        if (_user?.Identity?.IsAuthenticated != true)
            return Links(English ? $"Sign in with editing access to **{Display(title)}**. {steps}" : $"Bạn cần đăng nhập bằng tài khoản có quyền biên tập mục **{title}**. {steps}", "Đăng nhập", "/tai-khoan/dang-nhap");
        if (!_user.Allows(module, ContentAccess.Edit))
            return new() { Mode = "browse", Reply = English ? $"Ask an administrator for editing access to **{Display(title)}**." : $"Tài khoản của bạn chưa có quyền biên tập mục **{title}**. Bạn có thể đề nghị quản trị viên cấp quyền." };
        return _user.IsInRole(AdminAccount.Administrator)
            ? Links(steps, "Mở trang quản trị", "/tai-khoan/nguoi-dung")
            : Links(steps, title, "/quan-tri-noi-bo?tab=" + module + (create ? "&edit=0" : ""));
    }

    private ChatbotResponse Choose(bool infer, params Action[] actions) => new()
    {
        Mode = "clarify",
        Reply = "Bạn muốn thực hiện thao tác nào?",
        Suggestions = actions.Select(Label).ToList(),
        Options = infer ? actions.Select(action => new ChatOption(English ? EnglishLabel(action) : Label(action), () => Answer(action))).ToList() : []
    };

    private static readonly Dictionary<string, Action> ActionLabels =
        Enum.GetValues<Action>().SelectMany(action => new[] { Label(action), EnglishLabel(action) }
            .Select(label => (Key: Normalize(label), Value: action))).ToDictionary(pair => pair.Key, pair => pair.Value);

    private static readonly Regex ProcedureFollowUp = new(
        @"^(?:vay |the |con )?(?:minh )?(?:can quyen gi|can quyen nao|ai duoc phep|ai co quyen|co can dang nhap khong|lam the nao|lam sao|cac buoc|huong dan cu the|o dau|how do i do that|what are the steps|where is that|do i need to sign in|what permissions do i need)(?: vay)?$",
        RegexOptions.NonBacktracking);

    // Normalize only for site help. Never change catalog terms, project names,
    // stored questions, or what counts as a robotics topic.
    private static readonly Regex WebsiteSpelling = new(
        @"\b(?:web site|wedsite|wesbite|webiste|webstie|websit|websiet)\b", RegexOptions.NonBacktracking);
    private static readonly Regex WebSpelling = new(@"\b(?:wed|wep|wbe|webb|wweb)\b", RegexOptions.NonBacktracking);

    private static string SiteWording(string query)
    {
        var q = WebsiteSpelling.Replace(query, "website");
        // "Wed" by itself can refer to Wednesday. Require a site question or a Vietnamese cue.
        if (Has(q, "day la", "trang", "nay", "la gi", "gi", "j", "dung", "sd", "huong dan",
            "tren", "robolab", "this", "use", "navigate"))
            q = WebSpelling.Replace(q, "web");
        return q;
    }

    // Match the subject and the question together. A named third-party site,
    // a web-development question, or an extra subject must not match.
    private const string SiteVi = @"(?:cai )?(?:trang(?: web)?|web|website|site)(?: (?:cua )?(?:robolab|ban))?(?: nay)?";
    private static readonly Regex IntroductionVi = new(
        @"^(?:cho (?:minh )?(?:hoi |biet )?|minh muon biet |xin hoi |ban oi )?" +
        @"(?:(?:day la (?:mot )?|ten (?:cua )?)?" + SiteVi +
        @" (?:(?:ten )?la (?:mot )?(?:" + SiteVi + @" )?|noi ve |ve |chuyen ve |(?:dung )?(?:de )?lam )?(?:cai )?(?:gi|j)" +
        @"|(?:gioi thieu|thong tin|tong quan)(?: so luoc)?(?: ve)? " + SiteVi + @")" +
        @"(?: vay| v| the| day| z| a| ban| nhi)*$",
        RegexOptions.NonBacktracking);
    private const string SiteEn = @"(?:this|your|(?:the )?robolab) (?:site|website|web|page)";
    private static readonly Regex IntroductionEn = new(
        @"^(?:please )?(?:(?:what|which)(?: kind of| type of)? (?:website|site|web|page) (?:is this|am i on)" +
        @"|(?:what is|tell me about|about|explain|describe) " + SiteEn + @"(?: about| for| used for| called| s purpose)?" +
        @"|what does " + SiteEn + @" do|what is the (?:purpose|name) of " + SiteEn + @")$",
        RegexOptions.NonBacktracking);

    private static bool IsSiteIntroduction(string q) =>
        q is "website" or "web" or "trang web" or "website robolab" or "robolab website" or "trang web robolab" or
            "web nay" or "website nay" or "trang web nay" or "this site" or "this website" ||
        IntroductionVi.IsMatch(q) || IntroductionEn.IsMatch(q) ||
        IsWebsiteRequest(q) && Has(q, "chuc nang", "tinh nang gi", "lam duoc gi", "muc dich", "website features", "site features");

    private static readonly Regex SiteUseFollowUp = new(
        @"^(?:vay |the )?(?:(?:no )?(?:su dung|dung|sd)(?: no)? (?:nhu the nao|the nao|sao|de lam gi)|" +
        @"(?:cach|huong dan) (?:su dung|dung|sd)(?: no)?|how (?:do i|can i|to) use (?:it|this)|what is it for|what can i do here)$",
        RegexOptions.NonBacktracking);

    // Strip only instructions for using a site. The remaining subject must be
    // this site, so e.g. "how do I use the Amazon website" cannot match.
    private static readonly Regex GuideWording = new(
        @"\b(?:can you|chi (?:cho )?(?:minh|toi)|cho minh|(?:minh |toi )?(?:muon(?: biet)?|can|phai)|huong dan(?: minh| toi)?|hdsd|" +
        @"lam (?:sao|the nao|cach nao)(?: de)?|thi|cach|su dung|dung|sd|nhu (?:the )?nao|the nao|ra sao|sao|co gi|bat dau tu dau|" +
        @"how (?:do i|can i|to)|what can i do (?:on|with)|show me|please|help me|use|using|navigate|" +
        @"get started (?:with|on)|guide(?: to)?|help|the|this|your)\b", RegexOptions.NonBacktracking);

    private static bool IsSiteGuide(string query)
    {
        if (!Has(query, "dung", "sd", "hdsd", "huong dan", "co gi", "bat dau tu dau",
            "use", "using", "navigate", "get started", "guide", "help", "what can i do")) return false;
        var subject = string.Join(' ', GuideWording.Replace(query, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return subject is "website" or "web" or "site" or "trang web" or "trang nay" or "web nay" or "website nay"
            or "trang web nay" or "robolab" or "robolab site" or "robolab website" or "website robolab"
            or "web robolab" or "trang web robolab" or "website cua robolab" or "trang web cua robolab" or "web cua robolab";
    }

    private ChatbotResponse SiteOverview() => SiteLinks(T(
        "Đây là **RoboLab**, website của phòng nghiên cứu robot và tự động hóa. Bạn có thể xem các robot nhóm đang phát triển trong **Dự án**, đọc bài viết kỹ thuật ở **Kiến thức** và tìm hướng dẫn trong **Tài liệu**.\n\nThử nhập **AGV** vào **Tìm kiếm** để tìm hiểu về xe tự hành.",
        "This is **RoboLab**, the website of a robotics and automation research lab. Explore the team's robots in **Projects**, read technical articles in **Knowledge**, or find guides in **Documents**.\n\nTry entering **AGV** in **Search** to learn about automated guided vehicles."));

    private ChatbotResponse SiteGuide() => SiteLinks(T(
        "Bạn có thể xem nội dung công khai của RoboLab mà không cần đăng nhập.\n\n" +
        "1. Mở **Tìm kiếm**, nhập từ khóa như **AGV** hoặc **SLAM** rồi chọn một kết quả.\n" +
        "2. Nếu muốn xem theo chủ đề, mở **Dự án** để xem robot, **Kiến thức** để đọc bài viết hoặc **Tài liệu** để tìm hướng dẫn.\n" +
        "3. Để bình luận, hãy đăng nhập rồi nhập nội dung ở cuối dự án hoặc bài viết.",
        "You can browse public content on RoboLab without signing in.\n\n" +
        "1. Open **Search**, enter a keyword such as **AGV** or **SLAM**, then select a result.\n" +
        "2. Explore robots in **Projects**, read articles in **Knowledge**, or find guides in **Documents**.\n" +
        "3. To comment, sign in and use the comment box below a project or article."));

    private ChatbotResponse SiteLinks(string reply)
    {
        List<ChatSource> links = [
            new(T("Tìm kiếm", "Search"), "/Search", ""),
            new(T("Dự án", "Projects"), "/Projects", ""),
            new(T("Kiến thức", "Knowledge"), "/Knowledge", ""),
            new(T("Tài liệu", "Documents"), "/Docs", "")
        ];
        return new()
        {
            Mode = "browse",
            Reply = reply,
            Sources = links,
            RelatedLinks = links.Select(link => link.Url).ToList()
        };
    }

    private ChatbotResponse? WebsiteHelp(string query, IReadOnlyList<ChatTurn> history)
    {
        // Re-evaluate the last task for the current account. Never reuse a past
        // permission decision, a model's instructions or a user-supplied link.
        if (history.Count >= 2 && (ProcedureFollowUp.IsMatch(query) || SiteUseFollowUp.IsMatch(query)))
        {
            var prior = SiteWording(NormalizeQuestion(history[^2].Text));
            if (IsSiteIntroduction(prior) || IsSiteGuide(prior)) return SiteGuide();
            if (ProcedureFollowUp.IsMatch(query) && SiteAction(prior, actionsOnly: true) is { Mode: "browse" } guide)
                return guide;
        }
        var parts = Regex.Split(query, @"\s+(?:va sau do|sau do|roi|va|and then|and)\s+", RegexOptions.NonBacktracking);
        if (parts.Length == 2 && SiteAction(parts[0], actionsOnly: true) is { Mode: "browse" } first &&
            SiteAction(parts[1], actionsOnly: true) is { Mode: "browse" } second && first.Reply != second.Reply)
        {
            var sources = first.Sources.Concat(second.Sources).DistinctBy(s => s.Url).Take(4).ToList();
            return new()
            {
                Mode = "browse", Reply = $"{first.Reply}\n\n{second.Reply}",
                Sources = sources, RelatedLinks = sources.Select(s => s.Url).ToList()
            };
        }
        return SiteAction(query);
    }

    private ChatbotResponse? SiteAction(string query, bool actionsOnly = false)
    {
        // Do not give RoboLab instructions for accounts or controls on third-party sites.
        if (Has(query, "facebook", "youtube", "instagram", "tiktok", "reddit", "wordpress", "github", "amazon",
            "shopee", "zalo", "twitter", "netflix", "linkedin", "chatgpt", "google drive")) return null;
        query = SiteWording(query);
        if (IsSiteIntroduction(query)) return SiteOverview();
        if (IsSiteGuide(query)) return SiteGuide();
        var task = InterfaceHelp(query) ?? CommunityHelp(query) ?? AccountHelp(query) ?? CatalogHelp(query);
        if (task != null) return task;
        if (ActionLabels.TryGetValue(query, out var selected) &&
            (!actionsOnly || selected is not (Action.Projects or Action.Ongoing or Action.Completed or Action.Deployed or Action.Articles or Action.Documents or Action.Fields)))
            return Answer(selected);
        var subject = NavigationSubject(query);
        if (!actionsOnly)
        {
            if (Browse(subject) is { } navigation) return navigation;
            var page = string.Join(' ', PageDirections.Replace(subject, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (page is "contact" or "contact us" or "lien he" or "lien he va hop tac") return Answer(Action.Contact);
            if (page is "projects" or "du an") return Answer(Action.Projects);
            if (page == "homepage" || page == "chu" && Has(query, "trang chu")) return Browse("home");
            if (page != subject && Browse(page) is { } destination) return destination;
        }

        var project = Has(query, "du an", "san pham", "de tai", "project", "projects");
        var article = Has(query, "bai viet", "bai dang", "blog", "article", "post", "dang bai", "viet bai", "gui bai", "gui duyet bai", "chia se kien thuc");
        var doc = Has(query, "docs", "tai lieu", "bao cao", "slide", "docx", "pptx", "document", "documents");
        var lab = Has(query, "lab", "robolab", "phong thi nghiem");
        var account = Has(query, "tai khoan", "mat khau", "ho so", "account", "password");
        var contact = Has(query, "lien he", "lien lac", "ket noi voi", "contact", "reach out");
        var collaboration = Has(query, "hop tac", "collaborate", "collaboration", "partnership");
        var transfer = Has(query, "chuyen giao", "ban giao", "transfer", "nhuong quyen");
        var work = project || IsLabTopic(query) || Has(query, "cong nghe", "nghien cuu", "technology", "research");
        var how = Has(query, "lam sao", "lam the nao", "lam cach nao", "bang cach nao", "huong dan",
            "cach nao", "the nao", "can lam gi", "phai lam gi", "o dau", "toi muon", "minh muon", "khong the", "how", "where", "can i");

        if (transfer && (contact || work || subject is "chuyen giao" or "nhan chuyen giao")) return Answer(Action.Transfer);
        if (collaboration && (work || contact || subject == "hop tac")) return Answer(Action.Collaborate);
        if (lab && !project && !doc && !article && !actionsOnly && LabInformation(query, subject) is { } info)
            return info;
        if (lab && Has(query, "thuc tap", "tham gia", "gia nhap", "tuyen", "tuyen dung", "nhan sinh vien", "can them thanh vien"))
        {
            var join = Answer(Action.Contact);
            join.Reply = English ? "To ask about joining RoboLab, describe your experience, interests and availability on the contact page. " + join.Reply : (Has(query, "tuyen", "can them thanh vien", "nhan sinh vien") ? "Mình chưa có thông tin xác nhận Lab đang tuyển thành viên. " : "") +
                "Để hỏi về cơ hội tham gia nhóm, bạn có thể giới thiệu ngắn gọn chuyên môn, đề tài quan tâm và thời gian có thể tham gia qua mục **Liên hệ và hợp tác**.\n\n" + join.Reply;
            return join;
        }
        if ((contact && work) || subject is "lien he" or "lien lac" or "lien he voi ai" or "lien he ai" or "contact" or "thong tin lien he" ||
            lab && Has(query, "email", "dia chi", "so dien thoai")) return Answer(Action.Contact);

        // Treat the verb and its object as separate signals. "xem thêm" and "đang
        // nghiên cứu" must not be confused with "thêm" or "đăng" after accent folding.
        var create = Has(query, "dang tai", "up", "upload", "gui", "nop", "tao moi", "dua len", "tai len",
            "dang len", "them moi", "submit", "create", "post", "add", "publish", "viet bai", "chia se kien thuc") ||
            Regex.IsMatch(subject, @"\b(dang|them|tao) (mot |moi |cac )?(du an|de tai|san pham|bai viet|blog|noi dung|tai lieu)\b",
                RegexOptions.NonBacktracking) ||
            Has(query, "dang tren web") ||
            Regex.IsMatch(query, @"\b(?:dua|gui|dang|up) (?:du an|san pham|de tai|bai viet)\b(?: \w+){0,6} len\b", RegexOptions.NonBacktracking);
        var review = Has(query, "duyet", "xuat ban", "ban nhap", "cong khai du an", "approve", "publish");
        var edit = Has(query, "chinh sua", "sua du an", "cap nhat du an", "edit", "modify");
        var write = Has(query, "dang bai", "viet bai", "gui bai", "gui duyet bai", "chia se kien thuc", "submit an article");
        if (write && Has(query, "dang du an", "tao du an", "them du an")) return Choose(false, Action.Create, Action.Write);
        if (write || article && create && !project) return Answer(Action.Write);
        if (doc && Has(query, "add a document", "tai len", "dang tai lieu", "them tai lieu", "upload", "dua tai lieu len"))
            return Answer(Action.AddDocument);
        if (doc && !Has(query, "this project", "that project", "du an nay", "du an do") && Position(query) == 0 &&
            !IsLabTopic(subject) && Has(query, "xem truoc", "doc truc tiep", "xem truc tiep", "khong can tai", "khong tai",
            "cach tai", "preview", "download documents", "download a document", "doc online", "tai ve may", "lam sao de tai", "lam the nao de tai"))
            return Answer(Action.Read);
        if (Has(query, "tap chi", "magazine") && Has(query, "pdf", "tai ve", "doc", "tai tap chi", "download"))
            return Answer(Action.ReadMagazine);
        if (project && !doc)
        {
            if (edit) return Answer(Action.Edit);
            if (review || create || Has(query, "du an len web", "du an len trang"))
                return Answer(review && !Has(query, "tao", "them", "dang", "post", "create") ? Action.Review : Action.Create);
        }

        // No imperative is inferred from a bare noun. Let a specific subject pass
        // through to retrieval. Otherwise resolve ambiguous site actions or ask.
        if (actionsOnly) return null;
        if (create && !project && !article && !doc && !account &&
            Has(query, "tren web", "tren trang", "noi dung", "robolab", "dang len day"))
            return Choose(false, Action.Create, Action.Write, Action.AddDocument);
        if (account && (how || IsWebsiteRequest(query) || subject is "tai khoan" or "account" or "mat khau" or "password"))
            return Choose(false, Action.Login, Action.Register, Action.Reset, Action.Profile);
        if (IsWebsiteRequest(query) && !project && !doc && !article && !IsLabTopic(subject))
            return ClarifyWebsiteTask();
        if (how && !Has(query, "muon xem") && !IsLabTopic(subject) && !AsksProjectFact(query) && Position(query) == 0 &&
            !Has(query, "hoat dong", "nguyen ly", "tac gia", "giai thich", "nay", "do", "no", "so sanh") &&
            !MatchesPublicTopic(subject, query))
        {
            if (doc) return Choose(true, Action.Documents, Action.Read, Action.AddDocument);
            if (article && !project) return Choose(true, Action.Articles, Action.Write);
            if (project) return Choose(true, Action.Projects, Action.Create, Action.Edit, Action.Review, Action.Transfer, Action.Contact);
            if (lab || Has(query, "tren web", "tren website", "tren trang"))
                return Choose(true, Action.Contact, Action.Collaborate, Action.Projects, Action.Articles,
                    Action.Documents, Action.Write, Action.Create, Action.Register, Action.Profile);
        }
        return null;
    }

    private ChatbotResponse ProjectPublishingHelp(bool review)
    {
        var create = English ? "Open **Projects** → **Add project**, enter the title, discipline, lead and technologies, then select **Save draft**." : "Vào **Dự án** → **Thêm dự án**, nhập tên, lĩnh vực, chủ nhiệm đề tài và công nghệ sử dụng, rồi chọn **Lưu bản nháp**.";
        var publish = English ? "Open **Projects awaiting review**, check the draft, then select **Approve and publish**." : "Mở **Dự án chờ duyệt**, chọn bản nháp, kiểm tra nội dung rồi bấm **Duyệt và xuất bản**.";
        if (_user?.Identity?.IsAuthenticated != true)
            return Links(English ? (review ? "Only authorized reviewers can publish. " + publish :
                "Sign in with permission to add projects. " + create + " The project becomes public once a reviewer selects **Approve and publish**.") : review
                ? "Chỉ quản trị viên hoặc biên tập viên có quyền duyệt dự án mới được xuất bản. " + publish
                : "Bạn cần đăng nhập bằng tài khoản quản trị viên hoặc biên tập viên có quyền thêm dự án.\n\n" +
                  create + " Dự án chỉ hiện trên web sau khi người có quyền duyệt chọn **Duyệt và xuất bản**.",
                "Đăng nhập", "/tai-khoan/dang-nhap");

        if (!_user.Allows("projects", ContentAccess.Edit))
        {
            var denied = English ? "Your account cannot post projects. Ask an administrator for editing access to Projects." : "Tài khoản của bạn chưa có quyền đăng dự án. Hãy nhờ quản trị viên cấp quyền biên tập mục **Dự án**.";
            return _user.CanWriteArticle()
                ? Links(denied + T("\n\nNếu chỉ muốn giới thiệu dự án, bạn có thể gửi bài vào mục **Kiến thức**.", " You can submit an article about the project in Knowledge."),
                    "Viết bài giới thiệu", "/tai-khoan/chia-se-kien-thuc")
                : new ChatbotResponse { Mode = "browse", Reply = denied };
        }

        var canPublish = _user.Allows("projects", ContentAccess.Manage);
        var answer = (review, canPublish) switch
        {
            (true, true) => publish,
            (true, false) => English ? "You can edit a draft in **Projects awaiting review**. An authorized reviewer must publish it." : "Bạn có thể sửa bản nháp trong **Dự án chờ duyệt**. Người có quyền duyệt dự án sẽ thực hiện bước xuất bản.",
            (false, true) => English ? create + " " + publish : create + " Kiểm tra bản nháp rồi chọn **Duyệt và xuất bản**.",
            (false, false) => English ? create + " An authorized reviewer must publish it." : create + " Bản nháp sẽ nằm trong **Dự án chờ duyệt** để người có quyền duyệt xuất bản."
        };

        // Administrators use the separate portal. The account page redirects to its configured URL.
        if (_user.IsInRole(AdminAccount.Administrator))
            return Links(answer, "Mở trang quản trị", "/tai-khoan/nguoi-dung");
        return review
            ? Links(answer, "Dự án chờ duyệt", "/quan-tri-noi-bo/du-an/cho-duyet")
            : Links(answer, "Thêm dự án", "/quan-tri-noi-bo?tab=projects&edit=0");
    }

    private ChatbotResponse ContactHelp(bool transfer, bool collaboration)
    {
        // Only the details published on /Home/Contact may be shown. SMTP settings and
        // account emails are not public contact information.
        var channel = _contactEmail != null
            ? $"Bạn có thể gửi email cho RoboLab qua {_contactEmail}."
            : _hasContactAddress
                ? "Bạn có thể xem địa chỉ của RoboLab ở trang Liên hệ và hợp tác."
                : "RoboLab chưa công bố email hoặc địa chỉ liên hệ trên website.";
        if (English) channel = _contactEmail != null ? $"Email RoboLab at {_contactEmail}." : _hasContactAddress
            ? "The lab address is on the Contact and collaboration page." : "RoboLab has not published an email or address on the website.";
        if (!transfer)
        {
            if (collaboration) channel += English ? " Include your goals and the topic you would like to discuss." : " Khi đề xuất hợp tác, bạn nên nêu mục tiêu và nội dung muốn trao đổi.";
            return Links(channel, "Liên hệ và hợp tác", "/Home/Contact");
        }

        var steps = Projects.Any(p => p.IsCompletedProduct)
            ? "Vào **Sản phẩm hoàn thành**, tìm dự án rồi chọn **Liên hệ chuyển giao**."
            : "Mục **Sản phẩm hoàn thành** hiện chưa có dự án nào. Khi có sản phẩm phù hợp, hãy chọn **Liên hệ chuyển giao** trên thẻ sản phẩm.";
        if (English) steps = Projects.Any(p => p.IsCompletedProduct)
            ? "Open **Completed products** and select **Request transfer** on the project."
            : "There are no completed products listed yet.";
        var result = Links(English ? $"{steps}\n\n{channel} Include the project name and your intended use." : $"{steps}\n\n{channel} Khi liên hệ, hãy nêu tên dự án và nhu cầu ứng dụng.",
            "Liên hệ và hợp tác", "/Home/Contact");
        result.Sources.Add(new("Sản phẩm hoàn thành", "/Projects/Completed", ""));
        result.RelatedLinks.Add("/Projects/Completed");
        return result;
    }
}
