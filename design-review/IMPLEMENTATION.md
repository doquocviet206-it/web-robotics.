# RoboLab · Hệ thống giao diện

## Khi bổ sung màn hình

Các trang công khai dùng `_Layout`. Tài khoản cá nhân dùng `_UserAccountLayout` kế thừa trang công khai. Màn hình đăng nhập và quản trị dùng `_AdminLayout`. Hai layout gốc cùng nạp `_ThemeAssets` và đặt một `_ConfirmDialog` cuối trang. Bản in tạp chí có định dạng riêng để giữ khổ giấy và ngắt trang.

| Thành phần | Cách dùng |
|---|---|
| Màu và nền | Dùng `--bg-dark`, `--bg-card`, `--bg-inset`, `--text-primary`, `--text-secondary`, `--cyan-accent`, `--accent-ink` và `--border-color` từ [palette.css](../wwwroot/css/palette.css). Chọn màu theo chức năng để hỗ trợ cả hai nền. |
| Chữ và nhịp bố cục | Inter cho nội dung, JetBrains Mono cho nhãn kỹ thuật. Dùng `--font-title`, `--space-2`, `--space-4`, `--space-6`, `--page-space` và `--panel-space`. |
| Điều khiển và thẻ | [components.css](../wwwroot/css/components.css) quy định vùng chạm 44 px cho điều khiển chính, góc trường nhập 10 px, góc thẻ 16 px và bóng `--shadow-panel`. [liquid-controls.css](../wwwroot/css/liquid-controls.css) điều khiển tương tác chuột và bàn phím. `--motion` mặc định 160 ms. Tôn trọng tùy chọn giảm chuyển động. |
| Tiêu đề | Đặt `_PageHeading` và `.page-actions` trong `.page-heading`. Dùng `.admin-header` cho quản trị. Đặt hành động tạo ở đầu trang, lưu và hủy cạnh nhau trong `.editor-actions`. |
| Tìm kiếm và phân trang | Dùng `_SearchField` với [SearchField](../Models/SearchField.cs) trong `.filter-panel`. Chỉ truyền `SuggestUrl` khi có gợi ý. Giữ tên tham số, đường dẫn và bộ lọc khi tạo liên kết cho `_Pagination`. |
| Phản hồi | Dùng `_FlashMessages`, `.empty-state`, `.loading-status` và `role="status"` cho kết quả cập nhật. Đặt `data-confirm` và `data-confirm-label` trên form POST hoặc nút cần xác nhận. Giữ nguyên token chống giả mạo yêu cầu và kiểm tra quyền ở máy chủ. |
| Ngôn ngữ và chế độ sáng tối | Đặt một `_Preferences` trong mỗi màn hình. [theme.js](../wwwroot/js/theme.js) đọc `robolab-theme`. Bổ sung bản dịch tại [i18n.js](../wwwroot/js/i18n.js). Cung cấp `value` cố định cho option và giữ nguyên dữ liệu gốc bằng `translate="no"`. |

## Kiểm tra đã thực hiện

- Biên dịch Debug và xuất bản Release vào thư mục kiểm thử. Kiểm tra cú pháp 13 tệp JavaScript. Không có thay đổi mô hình EF so với migration mới nhất.
- Dùng MySQL tách biệt để kiểm tra 47 trang và trạng thái, gồm khách, người dùng, quản trị, danh sách trống, bộ lọc, biểu mẫu, hàng chờ duyệt, lịch sử và tạp chí.
- Nạp HTML của 47 trường hợp vào Chrome ở 390, 820 và 1440 px, mỗi cỡ dùng hai nền. Kiểm tra tràn ngang, phông chữ, biến giao diện, chuyển nền, mở và hủy 6 hộp thoại, đóng mở 10 menu. Đây là kiểm tra khung trình duyệt, chưa kiểm tra trên thiết bị vật lý.
- Kiểm tra tạo, sửa, xóa một tài liệu thử. Xem lịch sử theo loại và thao tác, đối chiếu trước và sau, kiểm tra giá trị bộ lọc khi đổi ngôn ngữ. Khách được chuyển đến đăng nhập, người dùng thường nhận 403 và quản trị viên xem được lịch sử trên cổng nội bộ.
- Kiểm tra gợi ý tìm kiếm, kết quả tải riêng, hàng chờ duyệt và xuất PDF với Chrome cài trên máy. MySQL đọc cột ngày của số tạp chí qua bộ chuyển đổi DateTime và DateOnly, giữ kiểu DATE hiện có.
- Kiểm tra trực tiếp trang chủ, ảnh thay thế trên thẻ dự án và lịch sử trống trên ứng dụng cục bộ. Các thao tác ghi thử chỉ thực hiện trong môi trường tách biệt.

## Kiểm tra lại sau khi thay đổi

Chạy `dotnet build` rồi `dotnet run --launch-profile http`. Mở [trang chủ](http://localhost:5191/), [dự án](http://localhost:5191/Projects), [kiến thức](http://localhost:5191/Knowledge), [quản trị](http://localhost:5192/quan-tri-noi-bo) và [lịch sử](http://localhost:5192/quan-tri-noi-bo/lich-su) theo đúng vai trò. Kiểm tra các kích thước trên, Tab, Esc, tên dài, ảnh lỗi, dữ liệu trống và các thao tác có xác nhận. Dùng dữ liệu thử riêng khi cần ghi. Nếu máy thiếu Chromium của Playwright, có thể đặt biến môi trường `MagazinePdf__BrowserChannel=chrome` cho tiến trình chạy ứng dụng khi đã cài Chrome.
