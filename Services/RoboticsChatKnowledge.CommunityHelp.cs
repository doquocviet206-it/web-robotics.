using web_robotics.Data;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    private ChatbotResponse? CommunityHelp(string query)
    {
        if (Has(query, "binh luan", "cmt", "bl", "comment", "comments", "xoa cau tra loi",
                "thu hoi cau tra loi", "my reply", "a reply", "view replies", "show replies", "see replies") ||
            query is "tra loi" or "reply" or "how do i reply" or "how to reply" or "how can i reply")
            return DiscussionHelp(query);

        // Titles and requests to read an article belong to the public catalog.
        var article = Has(query, "bai viet", "bai dang", "blog", "article", "articles", "my post", "my posts",
            "bai da gui", "bai cho duyet", "bai cua minh", "bai cua toi", "duyet bai", "sua bai", "xoa bai");
        if (article && Has(query, "chinh sua", "sua bai", "sua lai", "edit", "update", "xoa", "delete", "remove"))
        {
            var delete = Has(query, "xoa", "delete", "remove");
            if (_user?.Identity?.IsAuthenticated == true &&
                !_user.Allows("articles", delete ? ContentAccess.Manage : ContentAccess.Edit))
                return Links(T("Tài khoản của bạn không có quyền thực hiện thao tác này. Hãy gửi tiêu đề và đường dẫn bài viết cho quản trị viên qua **Liên hệ**.",
                    "Your account does not have permission to do this. Send the article title and link to the administrator via **Contact**."),
                    "Liên hệ và hợp tác", "/Home/Contact");
            if (delete && _user?.Identity?.IsAuthenticated != true)
                return Links(T("Chỉ tài khoản có quyền quản lý mục **Bài viết** mới được xóa bài. Đăng nhập để kiểm tra quyền của bạn.",
                    "Deleting articles requires management access to **Articles**. Sign in to check your access."),
                    "Đăng nhập", "/tai-khoan/dang-nhap");
            return EditorHelp("articles", T("Bài viết", "Articles"), delete
                ? T("Trong **Bài viết**, tìm đúng bài, chọn **Xóa** và chỉ xác nhận nếu bạn muốn xóa vĩnh viễn.",
                    "In **Articles**, locate the article and select **Delete**. Confirm only if you intend to permanently delete it.")
                : T("Mở **Bài viết**, chọn **Xem trước và sửa** bên cạnh bài cần sửa, kiểm tra nội dung rồi chọn **Lưu bài viết**.",
                    "In **Articles**, choose **Preview & Edit** beside the article, check your changes and select **Save article**."), false);
        }

        if (Has(query, "gui bai viet de duyet", "gui bai duyet", "gui duyet bai", "submit an article for review"))
            return Answer(Action.Write);

        if (article && Has(query, "duyet", "da gui", "tu choi", "khong hien",
                "chua hien", "chua thay", "tien do", "trang thai", "approve", "approved", "rejected",
                "moderate", "moderation", "pending", "published yet", "not showing") ||
            Has(query, "recent submissions", "my submissions"))
        {
            if (_user?.IsInRole(AdminAccount.Administrator) == true)
                return Links(T("Mở **Bài viết chờ duyệt**, đọc bài rồi chọn **Duyệt và xuất bản** hoặc **Từ chối bài**.",
                    "Open **Articles pending review**, read the submission, then approve and publish it or reject it."),
                    "Mở trang quản trị", "/tai-khoan/nguoi-dung");
            var info = T("Chỉ quản trị viên duyệt bài của thành viên. Bài được duyệt sẽ xuất hiện trong **Kiến thức**.",
                "Only administrators review member submissions. Approved articles appear in **Knowledge**.");
            if (_user?.IsInRole(AdminAccount.Editor) == true)
                return Links(info, "Kiến thức", "/Knowledge");
            return Links(info + T(" Đăng nhập bằng tài khoản gửi bài và mở **Hồ sơ cá nhân → Bài đã gửi gần đây** để xem trạng thái.",
                " Sign in with the account you used to submit it and check **Profile → Recent submissions**."),
                T("Hồ sơ cá nhân", "Profile"), "/tai-khoan/nguoi-dung");
        }

        if (Has(query, "viet bai", "dang bai", "gui bai", "chia se kien thuc", "post an article", "write an article",
                "submit an article", "publish an article", "write a post", "submit a post", "create a post") &&
            !Has(query, "dang du an", "tao du an", "them du an"))
            return Answer(Action.Write);
        return null;
    }

    private ChatbotResponse DiscussionHelp(string query)
    {
        var remove = Has(query, "xoa", "thu hoi", "delete", "withdraw", "remove", "retract");
        var edit = Has(query, "sua", "edit", "modify");
        var read = Has(query, "xem", "doc", "show comments", "show replies", "view", "read", "see");
        var reply = Has(query, "tra loi", "phan hoi", "reply", "respond");
        string text;
        if (remove || edit)
        {
            text = edit ? T("Hiện chưa có nút sửa bình luận. ", "There is no edit button for comments. ") : "";
            text += _user?.IsInRole(AdminAccount.Administrator) == true
                ? T("Chọn **Xóa** dưới bình luận hoặc câu trả lời rồi xác nhận.",
                    "Select **Delete** below the comment or reply and confirm.")
                : T("Đăng nhập bằng tài khoản đã đăng, chọn **Thu hồi** dưới bình luận hoặc câu trả lời của bạn rồi xác nhận. Chỉ quản trị viên mới xóa được bình luận của người khác.",
                    "Sign in as the author, choose **Withdraw** below your comment or reply and confirm. Only administrators can delete other people's comments.");
            text += T(" Xóa bình luận gốc sẽ xóa cả các câu trả lời.", " Removing a top-level comment also removes its replies.");
        }
        else if (read)
            text = T("Mở một dự án hoặc bài viết và cuộn đến **Bình luận**. Cuộn trong danh sách để xem thêm hoặc mở số câu trả lời dưới bình luận.",
                "Open a project or article and scroll to **Comments**. Scroll inside the list to see more or expand the reply count below a comment.");
        else
            text = T("Đăng nhập rồi mở một dự án hoặc bài viết và cuộn đến **Bình luận**. ",
                "Sign in, open a project or article and scroll to **Comments**. ") +
                (reply ? T("Chọn **Trả lời** dưới bình luận gốc, nhập nội dung rồi nhấn **Gửi**.",
                    "Select **Reply** under the original comment, type your reply and press **Send**.")
                : T("Nhập nội dung rồi chọn **Đăng bình luận**.",
                    "Type your message and select **Post comment**.")) +
                T(" Nội dung cần từ 1 đến 2.000 ký tự.", " Enter 1–2,000 characters.");

        var response = Links(text, "Dự án", "/Projects");
        response.Sources.Add(new("Kiến thức", "/Knowledge", ""));
        if ((!read || remove || edit) && _user?.Identity?.IsAuthenticated != true)
            response.Sources.Add(new("Đăng nhập", "/tai-khoan/dang-nhap", ""));
        response.RelatedLinks = response.Sources.Select(source => source.Url).ToList();
        return response;
    }
}
