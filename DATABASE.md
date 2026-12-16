#Cơ sở dữ liệu Robotics Lab

Website dùng Entity Framework Core 10 và MySQL. Xem [cấu hình kết nối](MYSQL.md).

## Chạy website

```powershell
dotnet restore
  dotnet run --project "web robotics.csproj"
```

Khi khởi động, ứng dụng áp dụng migration còn thiếu và nhập dữ liệu mẫu một lần trong transaction. Bảng `lich_su_khoi_tao` đánh dấu đã nhập; khởi động lại không ghi đè chỉnh sửa hoặc phục hồi dữ liệu đã xóa.

## Các bảng

| Bảng | Nội dung |
| --- | --- |
| thanh_vien | Thành viên và các điểm nổi bật |
| du_an | Dự án, thông số, công nghệ, trạng thái và tính năng |
| binh_luan_du_an | Bình luận và câu trả lời theo dự án |
| cong_bo_khoa_hoc | Công bố khoa học, tác giả, DOI và năm |
| bai_viet | Bài viết Markdown, phân loại, cấp độ và thẻ |
| tai_lieu | Tài liệu, phiên bản, kích thước và đường dẫn tải |
| tai_khoan | Tài khoản và phân quyền |
| ho_so_nguoi_dung | Thông tin hồ sơ |
| ban_nhap_du_an | Bản nháp dự án |
| binh_luan_bai_viet | Bình luận bài viết |
| so_tap_chi | Các số tạp chí |
| bai_viet_trong_so | Danh sách và thứ tự bài trong từng số |
| anh_bia_tap_chi | Ảnh bìa từng số |
| lich_su_khoi_tao | Trạng thái nhập dữ liệu mẫu |

Các bảng nội dung có khóa chính `Id`. Slug dự án và bài viết có chỉ mục duy nhất. Có chỉ mục phân loại và năm công bố. `Highlights`, `KeyFeatures`, `Tags` được lưu dạng mảng JSON và ánh xạ về `List<string>`.

Tên người phụ trách, tác giả và danh mục hiện được giữ dưới dạng chuỗi theo dữ liệu gốc; chưa thiết lập quan hệ khóa ngoại cho các trường này. `PublishedDate` giữ định dạng `dd/MM/yyyy` để tương thích giao diện.

Các controller, tìm kiếm và truy vấn dữ liệu của chatbot sử dụng `RoboticsDataService`. Các câu trả lời chuyên đề cố định của chatbot vẫn nằm trong mã nguồn. Dữ liệu khởi tạo trong `RoboticsMockData` chỉ được dùng bởi bộ khởi tạo.

Bình luận và câu trả lời được công khai ngay sau khi gửi. Admin có thể xóa bình luận; tác giả có thể thu hồi bình luận của mình. Thu hồi bình luận gốc sẽ xóa cả các câu trả lời.

## Cấu hình và sao lưu

Xem [hướng dẫn MySQL](MYSQL.md) để thiết lập kết nối và áp dụng migration. Có thể sao lưu database bằng mysqldump.

## Tài khoản quản trị

Tài khoản được lưu riêng trong `tai_khoan`. Vai trò Admin quản lý tài khoản và nội dung. Vai trò Biên tập viên có thể được cấp mức Không truy cập, Chỉ xem, Xem/thêm/sửa hoặc Xem/thêm/sửa/xóa cho từng nhóm dự án, bài viết, công bố và tài liệu. Chỉ Admin được chỉnh phân quyền. Khi nâng cấp, tài khoản Biên tập viên hiện có giữ quyền quản lý nội dung trước đó cho đến khi Admin thay đổi.

Khi cơ sở dữ liệu tài khoản còn trống, đặt `AdminAuth:Username` và `AdminAuth:Password` trước lần khởi động tạo tài khoản đầu tiên. Mật khẩu dài 6–128 ký tự. Ví dụ trên máy phát triển:

```powershell
dotnet user-secrets set "AdminAuth:Password" "<mật khẩu bạn chọn>" --project "web robotics.csproj"
dotnet run --project "web robotics.csproj"
```

Tên đăng nhập mặc định là `admin`. Môi trường triển khai có thể cấp mật khẩu khởi tạo qua biến `AdminAuth__Password`. Sau khi tạo Admin đầu tiên, bỏ mật khẩu khởi tạo khỏi cấu hình để chỉ giữ bản băm trong cơ sở dữ liệu. Thay đổi cấu hình khởi tạo không đổi mật khẩu của một tài khoản đã được tạo.

Đăng nhập Admin từ trang đăng nhập chung sẽ chuyển tới cổng quản trị (mặc định `http://localhost:5192/quan-tri-noi-bo`) mà không cần đăng nhập lại. Hai cổng dùng chung cookie xác thực trên cùng hostname. Có thể đặt `AdminPortal:Url` nếu URL cổng quản trị khác.
