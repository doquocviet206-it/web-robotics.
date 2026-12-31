using web_robotics.Data;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    // A reference to this interface is a reason to ask for the missing task.
    // "web" alone is not evidence that the user is asking about RoboLab.
    private static bool IsWebsiteRequest(string q) => Has(q,
        "trang web nay", "website nay", "web nay", "trang nay", "tren web", "tren website", "tren trang web",
        "website robolab", "trang web robolab", "web robolab", "website cua robolab", "robolab website", "robolab site",
        "this site", "this website", "your site", "your website", "on the site", "on the website", "this page",
        "site nay", "website cua ban", "web cua ban", "trang web cua ban");

    internal static bool MentionsThisSite(string message) => IsWebsiteRequest(SiteWording(NormalizeQuestion(message)));

    private ChatbotResponse ClarifyWebsiteTask() => new()
    {
        Mode = "clarify",
        Reply = T("Bạn đang ở mục nào và muốn làm gì trên RoboLab? Nếu gặp lỗi, hãy cho mình biết tên nút hoặc thông báo lỗi, không gửi thông tin tài khoản.",
            "Which part of RoboLab are you using, and what are you trying to do? If you see an error, share the button name or error message without any account details."),
        Suggestions = English
            ? ["Website guide", "Search", "Sign in", "Contact RoboLab"]
            : ["Cách dùng website", "Tìm kiếm", "Đăng nhập", "Liên hệ RoboLab"]
    };

    private ChatbotResponse? CatalogHelp(string q)
    {
        var projects = Has(q, "du an", "project", "projects");
        var posts = Has(q, "kien thuc", "bai viet", "articles", "article", "knowledge", "blog");
        var docs = Has(q, "tai lieu", "docs", "document", "documents", "docx", "pptx");
        var publications = Has(q, "cong bo", "bai bao", "publications", "papers", "research papers");
        var magazine = Has(q, "tap chi", "magazine", "magazines");
        var filter = Has(q, "bo loc", "loc theo", "loc du an", "loc bai", "loc tai lieu", "loc cong bo", "sap xep",
            "tim theo", "filter", "filters", "sort", "search by", "by date", "theo ngay", "theo nam", "theo linh vuc",
            "theo cap do", "theo ten", "theo trang thai", "theo chu de", "theo tac gia", "theo danh muc");
        var find = Has(q, "tim kiem", "cach tim", "tim o dau", "lam sao de tim", "where can i find", "how do i find",
            "how can i find", "how to find", "how to search", "how do i search", "how can i search");

        if (projects && Has(q, "xuat bao cao", "xuat excel", "xuat danh sach", "export", "project report"))
            return StaffGuide("projects", ContentAccess.Read, T(
                "Trong **Quản lý dự án**, lọc danh sách cần xuất rồi chọn **Xuất báo cáo** và định dạng Excel hoặc PDF.",
                "In **Project management**, filter the list, open **Export report** and choose Excel or PDF."));
        if (magazine && Has(q, "tao so", "tao tap chi", "bien tap", "xuat ban", "publish", "create", "edit"))
            return StaffGuide("articles", ContentAccess.Edit, T(
                "Trong **Quản lý tạp chí**, chọn **Tạo số tạp chí**, nhập nội dung rồi **Lưu và xem trước**. Cần quyền xuất bản để công khai số tạp chí.",
                "Open **Magazine management**, create an issue, enter the content and save a preview. Publishing an issue requires publishing permission."));
        if (magazine && Has(q, "doc", "tai", "xem", "muc luc", "toan man hinh", "pdf", "download", "read", "full screen", "fullscreen", "contents"))
            return Answer(Action.ReadMagazine);
        if (Has(q, "sao chep doi", "copy doi", "copy the doi") || publications && Has(q, "doi", "loc", "nam xuat ban", "year", "filter"))
            return Links(T("Vào **Công bố khoa học**, chọn lĩnh vực và năm xuất bản để lọc. Chọn tiêu đề để mở bài hoặc **Sao chép DOI** nếu có.",
                "Open **Publications** and filter by research area and publication year. Select a title to open the paper or **Copy DOI** when available."),
                T("Công bố khoa học", "Publications"), "/Research");
        if ((docs || Has(q, "trinh doc", "doc reader", "document reader")) && Has(q,
            "phong to", "thu nho", "chuyen trang", "sang trang", "vua khung", "zoom", "next page", "change pages"))
            return Links(T("Trong **Tài liệu**, chọn **Xem trước** nếu có. Dùng mũi tên hoặc chọn số trang để di chuyển. Dùng **+** và **−** để thay đổi cỡ trang, nhấn phần trăm để vừa khung.",
                "Select **Preview** where available in **Documents**. Use the arrows or page number to navigate. Use **+** or **−** to zoom and the percentage button to fit the page."),
                "Tài liệu", "/Docs");
        if (!projects && !posts && !Has(q, "tai len", "upload", "them tai lieu") &&
            (docs && Has(q, "tai ve", "tai xuong", "tai tai lieu", "download", "read online", "xem truc tuyen",
                "xem truoc", "doc truc tuyen", "doc online", "preview", "xem file", "mo file") ||
             Has(q, "nut xem truoc", "missing preview", "no preview", "preview button")))
            return Answer(Action.Read);
        // A named project or technical topic should still retrieve matching records.
        if (filter || find && !Has(q, "cua du an", "for project", "for the project", "this project", "du an nay")
            && !IsLabTopic(NavigationSubject(q)))
        {
            if (projects)
                return Links(T("Mở **Dự án**, nhập từ khóa, chọn **Lĩnh vực** hoặc **Trạng thái dự án** rồi nhấn **Lọc kết quả**. Mở **Thời gian và sắp xếp** nếu cần giới hạn thời gian.",
                    "Open **Projects**, enter a keyword and choose a field or project status. Use **Time and sorting** for a date range, then apply the filters."), "Dự án", "/Projects");
            if (posts)
                return Links(T("Vào **Kiến thức**, nhập từ khóa và chọn **Lĩnh vực** hoặc **Cấp độ**. Nếu mới bắt đầu, chọn **Cơ bản** rồi nhấn **Tìm bài viết**.",
                    "Open **Knowledge**, enter a keyword and select a category or level. Choose the beginner level for introductory material, then search the articles."), "Kiến thức", "/Knowledge");
            if (docs)
                return Links(T("Mở **Tài liệu**, nhập tên hoặc từ khóa rồi nhấn **Tìm tài liệu**. Chọn một danh mục để thu hẹp kết quả hoặc **Tất cả tài liệu** để bỏ lọc.",
                    "Open **Documents**, search by filename or keyword and choose a category. Select **All documents** to clear the filter."), "Tài liệu", "/Docs");
            if (publications) return Browse("cong bo");
        }
        if (Has(q, "tim kiem tren web", "tim kiem toan trang", "tim kiem noi dung", "tim theo tac gia", "khong co ket qua",
            "khong tim thay ket qua", "xoa bo loc", "dat lai bo loc", "search results", "search bar", "site search",
            "search the site", "search the website", "search by author", "clear filters", "no results", "o tim kiem") ||
            q is "cach tim kiem" or "tim kiem nhu the nao" or "how do i search" or "how to search" or "tim kiem o dau")
            return Links(T("Nhập chủ đề, tác giả hoặc từ khóa vào **Tìm kiếm**. Chọn loại nội dung, lĩnh vực hoặc **Thời gian và sắp xếp** để thu hẹp kết quả. Nếu không thấy kết quả, bỏ bộ lọc và thử từ khóa ngắn hơn.",
                "Enter a topic, author or keyword in **Search**. Narrow results by content type, field or **Time and sorting**. If there are no results, clear the filters and try a shorter keyword."), "Tìm kiếm", "/Search");
        return null;
    }

    private ChatbotResponse StaffGuide(string module, ContentAccess access, string steps)
    {
        if (_user?.Identity?.IsAuthenticated != true)
            return Links(T("Cần đăng nhập bằng tài khoản có quyền phù hợp. ", "Sign in with the required permissions. ") + steps,
                "Đăng nhập", LoginUrl);
        if (!_user.Allows(module, access))
            return Links(T("Tài khoản của bạn chưa có quyền này. Hãy liên hệ quản trị viên.",
                "Your account lacks this permission. Contact an administrator."), "Liên hệ và hợp tác", "/Home/Contact");
        return Links(steps, "Mở trang quản trị", "/tai-khoan/nguoi-dung");
    }

    private ChatbotResponse? InterfaceHelp(string q)
    {
        if (q is "huong dan su dung" or "hdsd" or "getting started" or "where do i start" or "bat dau tu dau" or
            "what can i do here" or "minh co the lam gi o day")
            return SiteGuide();
        if (Has(q, "doi logo", "doi ten website", "tuy chinh giao dien web", "change the site logo", "change the website logo",
                "change site colors", "site appearance", "moi nhan su", "tra cuu tai khoan", "phan quyen", "lich su thay doi",
                "invite staff", "manage users", "assign permissions", "change history", "trang quan tri", "admin panel"))
        {
            if (_user?.IsInRole(AdminAccount.Administrator) != true)
                return Links(T("Các chức năng này dành cho quản trị viên. Nếu bạn cần quyền truy cập, hãy liên hệ người quản lý RoboLab và nêu công việc cần thực hiện.",
                    "These controls are for administrators. Contact RoboLab and describe the task you need access to."), "Liên hệ và hợp tác", "/Home/Contact");
            if (Has(q, "logo"))
                return Links(T("Trong **Giao diện web**, bạn có thể đổi màu, tên và tiêu đề trang chủ. Hiện chưa có ô tải logo trong biểu mẫu này.",
                    "The **Website appearance** form controls colors, site name and home page text. It has no logo upload field."), "Mở trang quản trị", "/tai-khoan/nguoi-dung");
            return Links(T("Trong **Quản trị**, chọn **Mời nhân sự** để cấp quyền, **Tra cứu tài khoản** để tìm người dùng, **Lịch sử thay đổi** để xem hoạt động hoặc **Giao diện web** để chỉnh tên và màu sắc của website.",
                "In **Administration**, use **Invite staff** for role assignments, **Account lookup** to find a user, **Change history** to check activity or **Appearance** for site branding."),
                "Mở trang quản trị", "/tai-khoan/nguoi-dung");
        }
        if (Has(q, "danh dau trang", "luu yeu thich", "yeu thich", "bookmark", "bookmarks", "add to favorites") &&
            (IsWebsiteRequest(q) || Has(q, "du an", "bai viet", "article", "project", "tai lieu", "document")))
            return Links(T("Mình chưa thấy nút lưu yêu thích trong RoboLab. Bạn có thể mở trang cần lưu rồi dùng chức năng **Dấu trang** của trình duyệt.",
                "I couldn't find a Favorites control on RoboLab. Open the page and use your browser's **Bookmark** command to save it."), "Trang chủ", "/");
        if (Has(q, "doi ngon ngu", "chuyen ngon ngu", "nut vi en", "doi sang tieng anh", "doi sang tieng viet",
            "chuyen sang tieng anh", "chuyen sang tieng viet", "switch languages", "change language", "switch language",
            "switch to english", "switch to vietnamese", "change the language", "change the site language") ||
            Has(q, "website", "site", "web", "giao dien") && Has(q, "in english", "in vietnamese", "bang tieng anh", "bang tieng viet"))
            return Links(T("Ở đầu trang, nhấn **VI** để chuyển sang tiếng Anh hoặc **EN** để trở về tiếng Việt.",
                "Select **VI** at the top of the page to switch to English, or **EN** to return to Vietnamese."), "Trang chủ", "/");

        if (Has(q, "che do toi", "che do sang", "nen toi", "giao dien toi", "giao dien sang",
            "dark mode", "light mode", "dark theme", "light theme", "switch themes", "change the theme"))
            return Links(T("Nhấn biểu tượng **mặt trời hoặc mặt trăng** cạnh nút VI/EN ở đầu trang để đổi giữa chế độ sáng và tối. Nhấn lần nữa để đổi lại.",
                "Use the **sun or moon** beside VI/EN in the header to switch between light and dark mode. Select it again to switch back."), "Trang chủ", "/");

        if (Has(q, "thanh dieu huong", "mo menu", "menu o dau", "navigation menu", "mobile menu", "open the menu", "nut ba gach") ||
            q is "menu" or "menu help" || Has(q, "dien thoai", "mobile", "phone") && Has(q, "dieu huong", "navigate", "menu"))
            return Links(T("Nhấn nút **☰** ở đầu trang để mở menu. Chọn một mục hoặc nhập từ khóa vào ô **Tìm toàn trang**. Nhấn **×** để đóng menu.",
                "Open **☰** in the header. Choose a section or type a keyword into the site search box. Select **×** to close the menu."), "Trang chủ", "/");

        var chat = Has(q, "chat", "chatbot", "tro ly", "cuoc tro chuyen", "hoi thoai", "conversation", "assistant", "robolab ai");
        if (Has(q, "quyen rieng tu", "privacy policy", "chat privacy") ||
            chat && Has(q, "bao mat", "luu", "du lieu", "rieng tu", "private", "stored", "saved", "data", "privacy"))
            return Links(T("Hội thoại có thể được gửi đến Gemini. Đừng nhập mật khẩu, mã xác thực hay thông tin cá nhân. Nếu cần biết thời gian lưu dữ liệu, hãy hỏi RoboLab qua **Liên hệ**.",
                "Conversations may be sent to Gemini. Keep passwords, verification codes and personal details out of the chat. Ask RoboLab via **Contact** about data retention."),
                "Liên hệ và hợp tác", "/Home/Contact");
        if (chat && Has(q, "xoa", "lam moi", "bat dau lai", "tro chuyen moi", "chat moi", "lich su", "reset", "clear", "delete", "new chat", "new conversation", "history"))
            return Links(T("Chọn biểu tượng bút **Cuộc trò chuyện mới** ở đầu khung chat rồi xác nhận. Thao tác này xóa hội thoại và bản nháp trong khung chat. Nút **×** chỉ đóng khung.",
                "Select the **New conversation** pencil at the top of the chat and confirm. This clears the current thread and draft in the chat window. **×** just closes it."), "Trang chủ", "/");
        // Accent folding makes both "lỗi" and the last word of "trả lời" become "loi".
        if (chat && (Has(q, "loi") && !Has(q, "tra loi") || Has(q, "khong tra loi", "thu lai", "khong phan hoi",
            "bao loi", "bi loi", "retry", "not responding", "no response", "not working")))
            return Links(T("Nếu khung chat báo lỗi, kiểm tra kết nối rồi chọn **Thử lại**. Bạn cũng có thể nhập từ khóa vào ô **Tìm kiếm** để tra trực tiếp trên RoboLab.",
                "If chat shows an error, check your connection and select **Retry**. You can also use **Search** to look up the topic directly."), "Tìm kiếm", "/Search");
        if (chat && Has(q, "cach", "dung", "huong dan", "hoi gi", "xuong dong", "dung tra loi", "gui tin nhan",
            "mo chat", "use", "open", "line break", "new line", "stop", "send", "how", "what can") ||
            q is "chatbot" or "tro ly ai" or "xuong dong" or "shift enter")
            return Links(T("Mở biểu tượng robot ở góc dưới, chọn câu hỏi gợi ý hoặc nhập câu hỏi. **Enter** để gửi, **Shift + Enter** để xuống dòng. Khi trợ lý đang trả lời, nhấn nút vuông để dừng.",
                "Open the robot in the bottom corner and pick a suggestion or type a question. **Enter** sends it, **Shift + Enter** adds a new line. The square button stops a response in progress."), "Trang chủ", "/");

        if (Has(q, "bao loi", "bao cao loi", "gui phan hoi", "gui loi nhan", "gui lien he", "gop y", "lien he quan tri vien",
            "report a bug", "report an issue", "send feedback", "contact form", "send a message", "contact support"))
            return Links(T("Mở **Liên hệ và hợp tác**. Nếu có biểu mẫu, nhập họ tên, email và lời nhắn rồi chọn **Gửi lời nhắn**. Khi báo lỗi, nêu trang và các bước gây lỗi. Nếu biểu mẫu bị ẩn, dùng địa chỉ liên hệ được công bố nếu có.",
                "Open **Contact and collaboration**. If a form is available, enter your name, email and message and select **Send message**. For bugs, describe the page and steps to reproduce. If the form is hidden, use the contact details listed there, if any."),
                "Liên hệ và hợp tác", "/Home/Contact");

        return null;
    }
}
