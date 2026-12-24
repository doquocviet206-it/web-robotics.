# Kết nối MySQL

Website dùng MySQL cho nội dung, tài khoản và hồ sơ người dùng.

## Cấu hình trên máy phát triển

Trong Visual Studio, bấm phải dự án → Manage User Secrets, nhập cấu hình sau và thay thông tin cho phù hợp:

```json
{
  "ConnectionStrings:MySqlDatabase": "Server=localhost;Port=3306;Database=robotics_lab;User ID=robotics_app;Password=YOUR_PASSWORD;SslMode=Preferred;"
}
```

Không commit mật khẩu vào appsettings.json. User Secrets chỉ được tự động nạp khi chạy môi trường Development. Khi triển khai, đặt biến môi trường `ConnectionStrings__MySqlDatabase` bằng cấu hình bí mật của máy chủ; dùng TLS phù hợp với máy chủ MySQL.

Tài khoản cần quyền tạo bảng, chỉ mục và đọc/ghi trên database đích. Có thể nhờ quản trị viên tạo database `robotics_lab` với bộ ký tự `utf8mb4` trước khi chạy.

## Khởi tạo

```powershell
dotnet tool restore
dotnet ef database update --context MySqlRoboticsDbContext
dotnet run --project "web robotics.csproj"
```

Website áp dụng migration khi khởi động và nhập nội dung Lab một lần. Trình nhập bỏ qua dự án, bài viết và tài liệu đã có cùng đường dẫn. SQL sinh ra để xem trước nằm tại `Migrations/MySql/schema.sql`.

Ngày 18/11/2026, đã chuyển dữ liệu hiện có từ SQLite sang MySQL: 6 thành viên, 6 dự án, 6 bài viết, 5 công bố, 5 tài liệu. Đã đánh dấu SeedHistory để không nạp trùng dữ liệu mẫu. Đây là lần chuyển một lần, không đồng bộ hai database. Tệp `App_Data/robotics.db` vẫn được giữ lại.

Khi tạo migration mới, luôn chỉ rõ context:

```powershell
dotnet ef migrations add TenThayDoi --context MySqlRoboticsDbContext --output-dir Migrations/MySql
```


Tài liệu provider: https://dev.mysql.com/doc/connector-net/en/connector-net-entityframework-core.html
