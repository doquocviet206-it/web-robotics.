using System.Text.RegularExpressions;
using web_robotics.Data;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    private const string ProfileUrl = "/tai-khoan/ho-so/chinh-sua";
    private const string RecoveryUrl = "/tai-khoan/quen-mat-khau";
    private const string LoginUrl = "/tai-khoan/dang-nhap";
    private const string RegisterUrl = "/tai-khoan/dang-ky";
    private readonly bool _googleSignInEnabled =
        !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]) &&
        !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]);

    // A standalone registration request refers to RoboLab. Registration for a
    // course, a research team or a third-party service is a different task.
    private static readonly Regex RegistrationRequest = new(
        @"\b(?:dang ky|dang ki|register|registration|sign up|signup)(?: (?:for|on|at|tren|vao|in))?" +
        @"(?: (?:robolab|the site|this site|this website|trang web nay|web nay))?" +
        @"(?: (?:ntn|nhu the nao|ra sao|o dau|the nao|lam sao|khong duoc|bi loi))?$", RegexOptions.NonBacktracking);

    // Buttons in the workspace for signing out and Google sign-in are POSTs.
    // Link to the page containing the button, never to the POST itself.
    private ChatbotResponse AccountSteps(Action action) => action switch
    {
        Action.Login => Links(T(
            "Mở **Đăng nhập**, nhập tên đăng nhập và mật khẩu rồi chọn **Đăng nhập**. Nếu bạn đã đăng ký qua Google, hãy dùng nút Google trên trang này khi có.",
            "Open **Sign in**, enter your username and password, then select **Sign in**. If you registered through Google, use the Google button when available."),
            Label(action), LoginUrl),
        Action.Register => Links(T(
            "Mở **Đăng ký tài khoản**, chọn tên đăng nhập chưa sử dụng (3–80 ký tự, gồm chữ không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang). Nhập email, nhập mật khẩu 6–128 ký tự hai lần rồi chọn **Tạo tài khoản**.",
            "Open **Create an account**. Choose an unused username of 3–80 characters using English letters, numbers, dots, underscores or hyphens. Enter your email, type your 6–128 character password twice, then select **Create account**."),
            Label(action), RegisterUrl),
        Action.Reset => Links(T(
            "Mở **Quên mật khẩu**. Nếu dịch vụ email khả dụng, nhập tên đăng nhập và email trong hồ sơ rồi yêu cầu liên kết mới. Kiểm tra cả thư rác. Nếu trang báo email chưa khả dụng, hãy thử lại sau hoặc liên hệ quản trị viên. Tài khoản Google dùng liên kết khôi phục của Google trên trang này.",
            "Open **Forgot password**. If email is available, enter your username and profile email to request a new link. Check your spam folder too. If email is unavailable, try again later or contact the administrator. For Google accounts, use the Google recovery link on that page."),
            Label(action), RecoveryUrl),
        Action.Profile => Links(T(
            "Đăng nhập, mở **Chỉnh sửa hồ sơ**, cập nhật thông tin rồi chọn **Lưu thay đổi**. Khi đổi email hoặc số điện thoại, hãy nhập mật khẩu hiện tại hoặc xác thực lại bằng Google nếu được yêu cầu.",
            "Sign in, open **Edit profile**, update your details and select **Save changes**. When changing your email or phone, enter your current password or verify with Google if prompted."),
            Label(action), ProfileUrl),
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private ChatbotResponse? AccountHelp(string query)
    {
        // Reading public pages and contributing content have different requirements.
        // Keep upload, publishing and moderation requests with their own permission checks.
        var reading = Has(query, "xem", "doc", "duyet web", "truy cap", "tai ve", "tai tai lieu", "tim kiem",
            "read", "view", "browse", "access", "download", "search");
        var publicPage = IsWebsiteRequest(query) || Has(query, "the website", "the site", "du an", "bai viet",
            "tai lieu", "tap chi", "cong bo", "project", "projects", "article", "articles", "docs", "documents",
            "magazine", "publications");
        var requiresLogin = Has(query, "dang nhap", "dang ky", "tai khoan", "sign in", "signing in", "log in",
            "logging in", "login", "account", "register", "registration", "sign up") &&
            Has(query, "co can", "can phai", "bat buoc", "khong can", "chua dang nhap", "khong dang nhap",
                "do i need", "have to", "without", "required", "must i");
        if (publicPage && !Has(query, "dang bai", "dang du an", "gui duyet", "tai len", "chinh sua", "quan tri",
            "submit", "post", "publish", "edit", "upload", "admin", "my account", "my profile") &&
            (requiresLogin && (reading || IsWebsiteRequest(query)) ||
             Has(query, "mien phi", "mat phi", "ton phi", "tra phi", "free to use", "do i have to pay",
                 "is this site free", "is this website free", "is the website free", "is the site free")))
            return Links(T(
                "Bạn có thể xem dự án, đọc bài viết và tìm tài liệu công khai trên RoboLab miễn phí, không cần đăng nhập. Liên kết bên ngoài có thể có yêu cầu riêng. Để bình luận hoặc gửi bài, bạn cần đăng nhập và có quyền phù hợp.",
                "You can browse public projects, articles and documents on RoboLab for free without signing in. External links may have their own requirements. To comment or submit an article, sign in with the appropriate permissions."),
                T("Tìm kiếm", "Search"), "/Search");

        // "Do I need to sign in to post a comment?" is a comment question.
        // Keep account vocabulary out of project, article and document routing.
        if (Has(query, "du an", "san pham", "de tai", "bai viet", "dang bai", "viet bai", "tai lieu",
            "tap chi", "binh luan", "tra loi", "thuc tap", "tham gia", "gia nhap", "project", "projects", "post", "article", "articles",
            "document", "documents", "docs", "magazine", "comment", "comments", "reply", "download"))
            return null;

        var password = Has(query, "mat khau", "password", "doi mk", "mat mk", "quen mk");
        var google = Has(query, "google", "gmail");
        var account = Has(query, "tai khoan", "account", "tk");
        var login = Has(query, "dang nhap", "login", "log in", "sign in", "signin", "logging in", "signing in") || query == "dn";
        var register = query == "dk" || RegistrationRequest.IsMatch(query) ||
            (account || google) && Has(query, "dang ky", "dang ki", "register", "registration", "sign up", "signup",
                "tao tk", "tao tai khoan", "lap tai khoan", "tao mot tai khoan", "create account", "create an account", "create a robolab account");
        if (Has(query, "dang xuat", "thoat tai khoan", "logout", "log out", "sign out", "signout"))
            return Links(T(
                "Chọn ảnh đại diện để mở trang cá nhân. Trong menu **Tài khoản**, chọn **Đăng xuất**. Trên điện thoại, mở menu điều hướng nếu thanh bên đang ẩn.",
                "Open your profile, then select **Sign out** under **Account**. On mobile, open the navigation menu if the sidebar is hidden."),
                Label(Action.Profile), ProfileUrl);

        if (password && Has(query, "quen", "lay lai", "dat lai", "khoi phuc", "mat mat khau", "mat mk", "forgot", "forgotten", "reset", "recover", "lost")
            || Has(query, "reset email", "reset link", "password recovery", "lien ket khoi phuc", "email khoi phuc"))
            return AccountSteps(Action.Reset);

        if (password && Has(query, "doi", "thay doi", "cap nhat", "change", "update"))
        {
            if (google || _user?.HasClaim(AdminAccess.LoginProviderClaim, "google") == true)
                return Links(T(
                    "Tài khoản đăng nhập qua Google đổi mật khẩu trong tài khoản Google. Nếu quên mật khẩu, chọn liên kết khôi phục của Google trong **Quên mật khẩu**.",
                    "Change your password in your Google account. If you forgot it, use the Google recovery link under **Forgot password**."),
                    Label(Action.Reset), RecoveryUrl);
            return Links(T(
                "Đăng nhập, chọn **Đổi mật khẩu**, nhập mật khẩu hiện tại và nhập mật khẩu mới (6–128 ký tự) hai lần. Chọn **Lưu mật khẩu mới**.",
                "Sign in and open **Change password**. Enter your current password, type the new password (6–128 characters) twice, then save it."),
                T("Đổi mật khẩu", "Change password"), "/tai-khoan/doi-mat-khau");
        }

        if (Has(query, "anh dai dien", "avatar", "profile picture", "profile photo"))
            return Links(T(
                "Mở **Chỉnh sửa hồ sơ**, chọn ảnh PNG hoặc JPEG tối đa 2 MB. Nếu có khung cắt ảnh, căn chỉnh và chọn **Dùng ảnh này**. Để gỡ ảnh, chọn **Gỡ ảnh hiện tại**. Cuối cùng chọn **Lưu thay đổi**.",
                "Open **Edit profile** and choose a PNG or JPEG up to 2 MB. If the crop tool appears, adjust the image and choose **Use this image**. To remove it, select **Remove current photo**. Select **Save changes**."),
                Label(Action.Profile), ProfileUrl);
        if (Has(query, "doi ten dang nhap", "change my username", "change username", "rename my account"))
            return Links(T(
                "Bạn chỉ có thể xem tên đăng nhập. Để đổi tên hiển thị, sửa **Họ và tên** trong **Chỉnh sửa hồ sơ** rồi chọn **Lưu thay đổi**.",
                "Your username is read-only. To change the name shown on the site, update **Full name** under **Edit profile** and save."),
                Label(Action.Profile), ProfileUrl);
        if (Has(query, "ho so ca nhan", "chinh sua ho so", "sua ho so", "cap nhat ho so", "thong tin ca nhan",
            "doi ten hien thi", "doi email", "doi so dien thoai", "cap nhat email", "my profile", "edit profile",
            "update profile", "display name", "change my email", "change my phone", "update my email") || query is "profile" or "ho so")
            return AccountSteps(Action.Profile);
        if (Has(query, "xoa tai khoan", "xoa tk", "delete my account", "delete account", "close my account"))
            return Links(T(
                "RoboLab chưa có nút tự xóa tài khoản trong hồ sơ. Hãy liên hệ quản trị viên để yêu cầu hỗ trợ. Không gửi mật khẩu qua biểu mẫu.",
                "There is no self-service account deletion button in your profile. Contact the administrator for help and do not include your password."),
                "Liên hệ và hợp tác", "/Home/Contact");

        if (google && (login || register))
            return Links(_googleSignInEnabled
                ? T("Chọn nút Google trên trang đăng nhập hoặc đăng ký rồi chọn tài khoản Google có email đã xác minh.",
                    "Select the Google button on the sign-in or registration page and choose a Google account with a verified email.")
                : T("Đăng nhập bằng Google chưa được bật trên RoboLab. Nếu đã có tài khoản dùng mật khẩu, hãy đăng nhập bằng tên đăng nhập và mật khẩu. Nếu chỉ dùng Google, hãy liên hệ quản trị viên.",
                    "Google sign-in is unavailable on this RoboLab site. If you have a password account, use its username and password. If you only use Google, contact the administrator."),
                Label(register ? Action.Register : Action.Login), register ? RegisterUrl : LoginUrl);
        if (register || Has(query, "username requirements", "ten dang nhap bi trung", "password requirements") ||
            password && Has(query, "ky tu", "bao nhieu so", "do dai", "characters", "minimum", "length", "how long"))
            return AccountSteps(Action.Register);
        if ((login || account) && Has(query, "co can", "bat buoc", "can phai", "do i need", "have to", "without", "required"))
            return Links(T(
                "Bạn có thể xem nội dung công khai mà không cần đăng nhập. Muốn bình luận hoặc gửi bài, hãy đăng nhập bằng tài khoản có quyền tương ứng.",
                "You can browse public content without signing in. To comment or submit an article, sign in with the appropriate permissions."),
                Label(Action.Login), LoginUrl);
        if (login && Has(query, "khong duoc", "khong the", "khong dang nhap", "loi", "khong vao duoc",
            "can t", "cannot", "failed", "unable", "trouble", "not working"))
        {
            var help = Links(T(
                "Kiểm tra tên đăng nhập và mật khẩu trên trang **Đăng nhập**. Nếu đã đăng ký qua Google, dùng nút Google khi có. Nếu quên mật khẩu RoboLab, mở **Quên mật khẩu** để xem các lựa chọn khôi phục.",
                "Check your username and password on the sign-in page. If you registered through Google, use the Google button when available. If you forgot your RoboLab password, open **Forgot password** for recovery options."),
                Label(Action.Login), LoginUrl);
            help.Sources.Add(new(Label(Action.Reset), RecoveryUrl, ""));
            help.RelatedLinks.Add(RecoveryUrl);
            return help;
        }
        if (login) return AccountSteps(Action.Login);
        return null;
    }
}
