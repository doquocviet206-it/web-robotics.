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
        Action.Reset => Links(English ? "Select **Forgot password** and follow the instructions. For Google sign-in, use the Google recovery link on that page." : "Mở **Quên mật khẩu** và làm theo hướng dẫn. Nếu đăng nhập bằng Google, hãy dùng liên kết khôi phục của Google trên trang này.",
            "Quên mật khẩu", "/tai-khoan/quen-mat-khau"),
        Action.Register => Links(English ? "Open registration, enter your details, then select **Create account**." : "Mở **Đăng ký tài khoản**, nhập thông tin và chọn **Tạo tài khoản**.", "Đăng ký tài khoản", "/tai-khoan/dang-ky"),
        Action.Profile => Links(English ? "Sign in and open **Edit profile** to update your details or photo." : "Sau khi đăng nhập, mở **Chỉnh sửa hồ sơ** để cập nhật thông tin cá nhân hoặc ảnh đại diện.",
            "Chỉnh sửa hồ sơ", "/tai-khoan/ho-so/chinh-sua"),
        Action.Login => Links(English ? "Open **Sign in** and enter your username and password." : "Mở trang đăng nhập và nhập tên đăng nhập cùng mật khẩu của bạn.", "Đăng nhập", "/tai-khoan/dang-nhap"),
        Action.Read => Links(English ? "Open **Documents**. Select **Preview** if available or **Download** to save the file." : "Vào **Tài liệu**, tìm tệp cần đọc rồi chọn **Xem trước** nếu có. Nút **Tải về** lưu tệp gốc về máy.",
            "Tài liệu phòng Lab", "/Docs"),
        Action.ReadMagazine => Links(English ? "Open an issue, then use the table of contents or download the complete PDF." : "Mở số tạp chí bạn muốn đọc. Chọn **Mục lục** để tìm bài hoặc **Tải toàn bộ PDF** để lưu cả số.",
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
        @"^(?:vay |the |con )?(?:minh )?(?:can quyen gi|can quyen nao|ai duoc phep|ai co quyen|co can dang nhap khong|lam the nao|lam sao|cac buoc|huong dan cu the|o dau)(?: vay)?$",
        RegexOptions.NonBacktracking);

    private ChatbotResponse? WebsiteHelp(string query, IReadOnlyList<ChatTurn> history)
    {
        // Re-evaluate the last task for the current account. Never reuse a past
        // permission decision, a model's instructions or a user-supplied link.
        if (ProcedureFollowUp.IsMatch(query) && history.Count >= 2)
        {
            var prior = NormalizeQuestion(history[^2].Text);
            if (SiteAction(prior, actionsOnly: true) is { Mode: "browse" } guide)
                return guide;
        }
        var parts = Regex.Split(query, @"\s+(?:va sau do|sau do|roi|va|and)\s+", RegexOptions.NonBacktracking);
        if (parts.Length == 2 && SiteAction(parts[0], actionsOnly: true) is { Mode: "browse" } first &&
            SiteAction(parts[1], actionsOnly: true) is { Mode: "browse" } second && first.Reply != second.Reply)
        {
            var sources = first.Sources.Concat(second.Sources).DistinctBy(s => s.Url).ToList();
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
        if (ActionLabels.TryGetValue(query, out var selected) &&
            (!actionsOnly || selected is not (Action.Projects or Action.Ongoing or Action.Completed or Action.Deployed or Action.Articles or Action.Documents or Action.Fields)))
            return Answer(selected);
        var subject = NavigationSubject(query);
        if (!actionsOnly && Browse(subject) is { } navigation) return navigation;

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

        if (Has(query, "forgot my password", "reset my password", "quen mat khau", "dat lai mat khau", "khoi phuc mat khau", "forgot password", "reset password"))
            return Answer(Action.Reset);
        if (Has(query, "create an account", "create account", "dang ky tai khoan", "dang ki tai khoan", "tao tai khoan", "register", "sign up") || subject is "dang ky" or "dang ki")
            return Answer(Action.Register);
        if (Has(query, "chinh sua ho so", "cap nhat ho so", "doi anh dai dien", "edit profile")) return Answer(Action.Profile);
        if (subject is "dang nhap" or "dang nhap tai khoan" or "login" or "sign in" || Has(query, "log in", "sign in", "login")) return Answer(Action.Login);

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
        if (how && account) return Choose(true, Action.Login, Action.Register, Action.Reset, Action.Profile);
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
