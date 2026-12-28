# RoboLab · Bản đề xuất giao diện đã duyệt

Đây là bản khảo sát trước khi triển khai. [Hệ thống thiết kế và kết quả kiểm thử](./IMPLEMENTATION.md) mô tả bản đang chạy. Bản xem trước tham chiếu CSS của ứng dụng nên có thể thay đổi theo mã nguồn.

Khi ứng dụng chạy ở localhost:5191, chạy `python design-review/build.py` để tạo `preview.html` từ dữ liệu công khai cục bộ rồi mở tệp trong Chrome. Dùng thanh trên cùng để chọn trang, phiên bản, độ rộng và nền. Bản tĩnh bỏ JavaScript của website, vô hiệu hóa gửi biểu mẫu và liên kết. Không nhập thông tin thật. Mẫu quản trị mô phỏng AdminMagazines/Index.

## Cơ sở rà soát

Đã kiểm kê 54 tệp Razor gồm trang, layout, partial và cấu hình, 7 stylesheet trong wwwroot/css và _Layout.cshtml.css. Không tính mã thư viện. Đã lấy HTML công khai từ ứng dụng. Các trang cần đăng nhập được đánh giá qua mã nguồn. Chưa kiểm thử hồi quy.

| Vị trí trong Views | Hiện trạng và hướng xử lý sau duyệt |
|---|---|
| Home/Index | Giữ robot, mạch, chuyển động, logo và nút khám phá. Ảnh dự án có nguồn sai làm vỡ bố cục. Thêm dự phòng khi ảnh lỗi ở cả slide và thẻ. |
| Home/About | Action chuyển về #about-lab. Đồng bộ section đang dùng, kiểm tra liên kết trước khi xử lý view cũ. |
| Home/Contact | Thẻ dùng khoảng đệm riêng p-4/p-md-5. Dùng nhịp trang nội dung. |
| Home/Privacy, Shared/Error | Còn văn bản mẫu tiếng Anh. Cần nội dung chính sách do chủ website xác nhận. Trang lỗi dùng khung trạng thái, mã yêu cầu và lối về. |
| Projects/Index | Tiêu đề dài, nút sản phẩm và lọc cạnh tranh. Phân cấp nút viền và nút chính, đồng bộ nhãn lọc. |
| Projects/Completed | Tiêu đề giữa, ảnh đặt chiều cao riêng. Dùng cùng khung danh mục và ảnh 16:9. |
| Projects/Detail | display-5 khác bài viết display-6. Dùng tiêu đề chi tiết chung, cho bảng kỹ thuật cuộn trong vùng riêng. |
| Knowledge/Index, _ArticleResults | Thanh tìm kiếm chuyển hàng ở lg, trạng thái trống dùng alert. Giữ cơ chế tải hiện tại, thêm trạng thái đang cập nhật và nút đặt lại. |
| Knowledge/Detail, Shared/_Discussion | Cùng dạng nội dung dài với dự án. Chia sẻ nhịp tiêu đề, thông tin tác giả, khung bình luận và phản hồi lỗi. |
| Research/Index | Hai select tự gửi. Giữ hành vi và thêm nhãn rõ ràng, căn theo thanh lọc dự án. |
| Docs/Index | Header riêng pb-3. Dùng tiêu đề chung và căn thao tác tải cùng mép. |
| Search/Index | Dùng form-control-lg và g-3 khác danh mục. Giữ ô tìm kiếm nổi bật, chuẩn hóa chiều cao và khoảng cách. |
| Magazines/Index | H1 đơn và danh sách số. Thêm cùng cấp tiêu đề, trạng thái trống và khoảng cách danh mục. |
| Magazines/Read, _IssueContent, Pdf | Bản đọc và xem thử dùng hai layout. Ánh xạ cùng màu chữ, nút quay lại, khoảng đọc. Cách ly CSS in theo trang, không đổi kích thước PDF. |
| Account/Login, Register, ForgotPassword | Dùng layout quản trị, khác kiểu chữ trang công khai. Giữ auth-panel, chung kiểu chữ và phân cấp gửi, đăng nhập khác, quay về. |
| Account/AccessDenied | Giữ hướng dẫn theo quyền, dùng khung lỗi chung, hành động chính rõ ràng. |
| Account/UserHome, EditProfile, _ProfileAvatar | Dùng sidebar và form Bootstrap. Căn theo nhịp trang, thống nhất avatar thiếu ảnh và vị trí lưu. |
| Account/ChangePassword | Hai layout và ba style trực tiếp. Chia sẻ form mật khẩu với hai vùng bao. |
| Admin/Index, _Editor, _ListState | Sidebar riêng, có màn hình soạn và xem thử. Giữ độ rộng làm việc, gom đầu trang, bộ lọc và thanh lưu/hủy. |
| Admin/ArticleReviews, ProjectReviews, _ArticleReviewRows, _ProjectReviewRows | Header và bảng song song. Dùng chung trạng thái trống, chờ cập nhật, lỗi và nhóm thao tác. |
| Admin/ReviewArticle | Giữ vùng đọc, tách nút từ chối khỏi duyệt, xác nhận có tên bài. |
| Admin/History | Khung history riêng. Dùng chung thanh tìm, phân trang và đầu trang, giữ so sánh hai cột chuyển một cột. |
| AdminAccounts/Index, Users, EditUser | Đã có _ManagementHeader và _ContentPermissions. Tái dùng mẫu này cho nút quay lại, bảng và thao tác tài khoản. Không sửa quyền. |
| AdminMagazines/Index, Edit | Trống hiện là đoạn văn, bảng có nhiều cột. Dùng trạng thái trống có nút tạo, vùng cuộn bảng và thanh lưu chung. |
| AdminSite/Index | Form cấu hình có style trực tiếp. Chuyển thành lớp dùng chung, giữ ưu tiên màu người quản trị đặt. |

## Quy ước triển khai đề xuất

- Giữ palette.css làm nguồn màu. Nền tối #081d33, bề mặt #102b43, nhấn #65d8ff trên chữ #04243d. Nền sáng #f2f8fc, bề mặt trắng, nhấn #075878. Giữ màu trạng thái riêng và kèm chữ.
- site.css và refinement.css đặt lại nhiều biến nền, viền và màu nhấn. refinement.css có 53 khai báo !important. Hợp nhất tại nguồn theo thứ tự palette, theme, component, ngoại lệ trang. Không chép lớp ghi đè thử nghiệm vào sản phẩm. Kiểm tra stylesheet cô lập _Layout.cshtml.css trước khi bỏ quy tắc cũ.
- Dùng Inter 16/1.6 thay Segoe UI 15 ở quản trị, dự phòng Segoe UI. JetBrains Mono dành cho mã và nhãn kỹ thuật. H1 nội dung 26–36px, nhịp 4/8/12/16/24/32/48px. Thẻ 16px, trường 10px, nút chính dạng viên, vùng chạm 44px. Bóng nhẹ, hover 160ms, dịch lên tối đa 3px, tắt chuyển động theo tùy chọn hệ thống.
- Giữ _Layout, _AdminLayout, _UserAccountLayout. Tái sử dụng _RoboLabLogo, _AccountHeaderControls, _LanguageToggle và _BackToTop. Duy trì navbar, footer và sidebar theo vai trò. Dùng chung trạng thái đang chọn, focus, nhãn và khoảng cách. Giữ thanh điều hướng thu gọn trên màn nhỏ.
- Tách partial tiêu đề, bộ lọc, phản hồi, phân trang và hộp xác nhận. Nút tạo ở đầu bên phải, lưu cuối form, hủy kế bên, xóa tách riêng. Nút gửi hiển thị tiến trình, lỗi sát trường, vùng thông báo aria-live, trống có hành động khắc phục. Hộp thoại giữ focus, Esc để đóng và trả focus về nút gọi.
- Sau duyệt kiểm tra các màn hình trên ở 390, 820 và 1440px, hai nền, bàn phím, giảm chuyển động, tên dài, ảnh hỏng, không có dữ liệu, tải lỗi và các vai trò. Kiểm tra lại tìm kiếm, duyệt, soạn thảo, bình luận, PDF và lịch sử trên môi trường thử.
