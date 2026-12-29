# RoboLab — Giao diện trang chủ

## Mục đích

Người học và đối tác cần nhận ra phòng Lab, xem dự án và tìm bằng chứng kỹ thuật ngay từ phần đầu. Giữ nguyên tên tùy chỉnh, dữ liệu và liên kết do hệ thống cung cấp.

## Bố cục

Thanh điều hướng sát mép trên. Logo thật bên trái, liên kết chính ở giữa, công cụ tài khoản ở bên phải. Nút trợ lý nổi cố định ở góc dưới bên phải khi tính năng này được bật. Dưới 1180 px, dùng menu hiện có để mở danh sách trang.

Khung mở đầu rộng toàn trang, cao khoảng 35% chiều rộng màn hình trên máy tính. Đặt tiêu đề và hai hành động trong vùng tối bên trái. Giữ trọn khuôn mặt robot ở bên phải. Trên điện thoại đặt ảnh phía trên phần chữ và tránh phủ nút lên ảnh. Dải dự án đứng riêng. Ảnh nguyên mẫu sử dụng ảnh bìa của hệ thống. Mũi tên chuyển dự án bằng tay và giữ tiêu điểm trên nút.

Danh sách lĩnh vực đứng sau dải dự án. Mỗi dòng có mô tả. Chỉ hiển thị mũi tên nếu có dự án khớp. Phần giới thiệu, dự án, ảnh thực tế, số liệu và kiến thức tiếp tục cùng trục căn lề. Hiển thị phần tạp chí khi có số đã đăng.

## Màu và kiểu chữ

- Nền đầu trang xanh navy #021226, dải dự án #03162c, chữ trắng, đường phân cách #42607d.
- Hành động chính dùng #0961db với chữ trắng. Dùng xanh lơ #49e7ff cho nhãn dự án trên nền tối.
- Tiêu đề mặc định dùng Inter Tight 700 tự lưu trữ. Tiêu đề tùy chỉnh, nội dung và nhãn tiếng Việt dùng Manrope. Cỡ chữ linh hoạt và hỗ trợ tiêu đề dài.
- Các phần đọc nội dung dùng biến màu sáng và tối của trang. Duy trì độ tương phản văn bản thường tối thiểu 4,5 trên 1.

## Giao diện dùng chung

Thanh điều hướng giữ logo bên trái trên cả hai chế độ sáng và tối. Nút trợ lý nổi ở góc dưới bên phải màn hình khi tính năng này được bật. Trên màn hình rộng tối đa 540 px, bảng chọn chứa tìm kiếm, ngôn ngữ và giao diện.

Các trang danh mục dùng cùng khung nội dung rộng tối đa 88rem. Dự án có ảnh hiển thị theo hai cột, dự án thiếu ảnh dùng một hàng chữ. Bài viết và tài liệu ưu tiên tên, thông tin xuất bản và hành động đọc hoặc tải. Chỉ hiển thị ảnh bìa đã cung cấp.

Biến màu, kiểu chữ, khoảng cách và bo góc nằm trong wwwroot/css/palette.css. Nút và ô nhập cao tối thiểu 44 px. Bán kính nút 8 px, thẻ 12 px, bảng và hộp thoại 16 px. Quản trị dùng nền trung tính, giữ màu riêng cho lỗi và trạng thái.

## Khu vực tài khoản và quản trị

Các trang sau đăng nhập dùng chung `_WorkspaceLayout`, `_SiteHeader` và `_WorkspaceNavigation`. Nhóm liên kết hiển thị theo quyền hiện có. Phần phân quyền tại máy chủ vẫn quyết định quyền truy cập. Hồ sơ và biểu mẫu mật khẩu dùng chung cho các vai trò.

Thanh trên cao 72 px, giảm còn 64 px trên điện thoại. Cột điều hướng rộng 252 px. Dưới 1080 px, mở menu bằng nút cạnh logo và dùng Escape để đóng. Tệp `wwwroot/css/workspace.css` định dạng chung cho bảng, biểu mẫu và trang hồ sơ.

## Chuyển động và tiếp cận

Ánh sáng nhẹ đi theo con trỏ trên robot. Ảnh nền đứng yên. Tắt chuyển động trên màn hình cảm ứng và khi người dùng chọn giảm chuyển động. Mọi hành động chính phải dùng được bằng bàn phím. Không dùng màn hình chờ giả lập.

## Tài nguyên

Ảnh robolab-studio.webp và robolab-studio-small.webp là hình minh họa tạo từ robolab-hero.webp. Không dùng ảnh này làm bằng chứng về sản phẩm của Lab. Giữ ảnh dự án thật và logo gốc. Nguồn tạo ảnh ở .impeccable/provenance. Xem quy tắc tại wwwroot/css/home.css và hành vi tại wwwroot/js/lab-home.js.
