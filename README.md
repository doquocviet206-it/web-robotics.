# web-robotics

## Tạp chí RoboLab

Mở **Tạp chí** từ trang quản trị bài viết để tạo số, chọn bài đã phê duyệt và sắp xếp mục lục. Người có quyền sửa bài viết có thể lưu và xem trước bản nháp. Người có thêm quyền xuất bản có thể công bố số tại `/tap-chi`.

Máy chủ cần Chromium để tạo tệp PDF. Sau khi build, cài trình duyệt Playwright bằng PowerShell:

```powershell
pwsh bin/Debug/net10.0/playwright.ps1 install chromium
```

Chạy lệnh cài đặt bằng tài khoản chạy ứng dụng hoặc cấu hình `PLAYWRIGHT_BROWSERS_PATH` để tài khoản đó truy cập được trình duyệt. Trên máy đã có Microsoft Edge, có thể đặt `MagazinePdf__BrowserChannel=msedge`. PDF chứa ảnh bìa và ảnh bài viết lưu trong thư mục ảnh hoặc tải lên của website. Để xuất ảnh đang đặt trên máy chủ bên ngoài, hãy tải ảnh lên website và cập nhật bài viết trước khi xuất.
