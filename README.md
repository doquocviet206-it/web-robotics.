# web-robotics

## Đọc tài liệu tại /Docs

Nút **… Xem thêm** mở tài liệu trong trang. Với tệp PDF trong `wwwroot`, dùng đường dẫn công khai của chính tệp, bắt đầu bằng `/`. Với Word hoặc PowerPoint, xuất toàn bộ tài liệu thành PDF rồi đặt cạnh tệp gốc, giữ cả đuôi gốc trong tên. Ví dụ, đặt `robot-agv.docx.pdf` cạnh `robot-agv.docx` và `robot-agv.pptx.pdf` cạnh `robot-agv.pptx`. Khi sửa bản gốc, xuất lại PDF cùng lúc. Chỉ đưa nội dung công khai vào `wwwroot`.

Trình đọc dùng PDF.js 5.6.205 (Apache-2.0, xem `wwwroot/lib/pdfjs/LICENSE`). Máy chủ không cần Office. Đường dẫn tải xuống vẫn trỏ đến tệp gốc, kể cả khi chưa có bản đọc.

## Email và mật khẩu tài khoản

Người dùng đổi mật khẩu của chính mình tại `/tai-khoan/doi-mat-khau` bằng mật khẩu hiện tại. Các phiên khác sẽ hết hiệu lực. Khi quên mật khẩu, mở `/tai-khoan/quen-mat-khau` trên website công khai và nhập tên đăng nhập kèm email. Hệ thống chỉ gửi đến địa chỉ đã lưu trong hồ sơ. Tài khoản cũ chỉ có số điện thoại cần đăng nhập và bổ sung email trước khi có thể tự khôi phục. Tài khoản Google dùng trang khôi phục của Google.

Quản trị viên tạo nhân sự bằng lời mời qua email. Người nhận tự đặt mật khẩu. Nếu thư mời hết hạn, dùng chức năng Quên mật khẩu để yêu cầu liên kết khác. Trước khi triển khai, các tài khoản quản trị cũ cũng nên bổ sung email ở hồ sơ cá nhân. Cấu hình khởi tạo Admin đầu tiên được mô tả trong [DATABASE.md](DATABASE.md).

### Kết nối SMTP

Khi phát triển, mở **Manage User Secrets** của dự án và thêm các khóa bên dưới vào tệp bí mật hiện có. Giữ nguyên chuỗi kết nối cơ sở dữ liệu. Thay giá trị ví dụ bằng thông tin của nhà cung cấp SMTP. Trên máy chủ, dùng kho bí mật hoặc biến môi trường trong cột cuối.

| Khóa User Secrets | Giá trị ví dụ | Biến môi trường |
|---|---|---|
| `Smtp:Host` | `smtp.example.org` | `Smtp__Host` |
| `Smtp:Port` | `587` cho STARTTLS hoặc `465` cho TLS ngay khi kết nối | `Smtp__Port` |
| `Smtp:From` | `no-reply@example.org` đã được phép gửi | `Smtp__From` |
| `Smtp:Username` | Tên đăng nhập SMTP | `Smtp__Username` |
| `Smtp:Password` | Mật khẩu ứng dụng hoặc thông tin xác thực SMTP do nhà cung cấp cấp | `Smtp__Password` |
| `AdminPortal:PublicUrl` | `https://robotics.example.org` cho website công khai | `AdminPortal__PublicUrl` |
| `PasswordReset:LifetimeMinutes` | Mặc định 30 phút, cho phép 1–60 phút | `PasswordReset__LifetimeMinutes` |

Không ghi mật khẩu SMTP vào mã nguồn, lịch sử lệnh hay tệp cấu hình có trong Git. Nếu dùng máy chuyển tiếp không yêu cầu xác thực, bỏ cả tên đăng nhập và mật khẩu. Chỉ môi trường Development với địa chỉ IP loopback và không dùng thông tin đăng nhập mới hỗ trợ máy nhận thư thử không có TLS.

Khởi động lại ứng dụng sau khi cấu hình. Trong Development, URL mặc định là `http://localhost:5191` và chỉ dùng được khi mở thư trên máy chạy website. Ngoài Development phải đặt URL công khai HTTPS. Không cấu hình dịch vụ viết lại liên kết làm mất phần `#code=`. Trang đặt lại cần JavaScript để chuyển mã vào biểu mẫu POST. Mở thư hoặc bấm xem trước không làm mất hiệu lực của liên kết.

Ứng dụng gửi thư trong hàng đợi bộ nhớ. Nếu khởi động lại trước khi gửi xong hoặc nhà cung cấp từ chối thư, người dùng có thể yêu cầu lại. Kiểm tra log `AccountMail` khi không nhận được email. Khi chạy nhiều máy chủ, dùng chung kho khóa ASP.NET Core Data Protection được bảo vệ và cùng tên ứng dụng. Mỗi lần đổi hoặc đặt lại mật khẩu sẽ tăng `PasswordVersion` trong cùng câu lệnh cập nhật, thu hồi cả các liên kết chưa dùng. Người dùng được gửi thông báo sau khi thay đổi thành công.

### Kiểm thử phục hồi tài khoản

Chạy [tests/password_recovery.py](tests/password_recovery.py) bằng Python 3.10 trở lên với hai đối số là thư mục đầu ra của `dotnet publish -c Release` và đường dẫn tệp JSON tạm ngoài Git. Dùng riêng cơ sở dữ liệu MySQL thử nghiệm tên `robolab_password_test` trên máy cục bộ. Bài thử tạo dữ liệu và dùng các cổng 5321, 5322, 10289. Hộp thư thử chỉ nhận trên loopback. Bài thử mất hơn một phút để kiểm tra hết hạn.

Tệp JSON thử nghiệm cần có dạng sau, với tên đăng nhập và mật khẩu riêng cho môi trường thử.

```json
{
  "ConnectionStrings": {
    "MySqlDatabase": "Server=127.0.0.1;Port=33839;Database=robolab_password_test;User=mailtest;Password=REPLACE_WITH_RANDOM_TEST_SECRET"
  },
  "AdminAuth": {
    "Username": "testadmin",
    "Password": "REPLACE_WITH_ANOTHER_TEST_SECRET"
  }
}
```
## Trợ lý RoboLab

Mở biểu tượng robot ở góc dưới trang, hỏi “Robot AGV hoạt động thế nào?” rồi hỏi tiếp “Ai phụ trách?”. Trợ lý tìm trong dự án, bài đã xuất bản, tài liệu và công bố của Lab. Nút **Cuộc trò chuyện mới** xóa lịch sử trên trang. Tải lại trang cũng bắt đầu một cuộc trò chuyện mới.

Máy chủ kiểm tra chủ đề trước khi gọi Gemini. Trợ lý hỗ trợ RoboLab, robot, tự động hóa và cách dùng website. Máy chủ phân biệt xem, tạo, sửa, duyệt, chuyển giao và liên hệ trước khi tìm nội dung. Hướng dẫn và liên kết được tạo theo quyền hiện tại. Email liên hệ lấy từ trang Liên hệ và hợp tác. Với chủ đề mới, trợ lý đối chiếu từ khóa với tiêu đề và thẻ của nội dung công khai.

Khi thao tác chưa rõ, Gemini có thể chọn một chức năng trong danh sách do máy chủ cung cấp. Máy chủ kiểm tra lựa chọn và tự tạo hướng dẫn. Nếu thiếu khóa, lựa chọn không hợp lệ hoặc quá thời gian chờ phân loại (tối đa 8 giây), trợ lý đưa ra các lựa chọn để người dùng xác nhận. Trong lượt kế tiếp, giao diện gửi riêng câu hỏi đang chờ làm rõ. Người dùng có thể bấm nút hoặc gõ số thứ tự.

Riêng câu “Ai là GOAT của bóng đá?” có câu trả lời cố định trong `Chatbot:FixedReplies`. Máy chủ so khớp toàn bộ câu sau khi chuẩn hóa dấu và chữ hoa thường. Giao diện bỏ qua lượt trả lời cố định, từ chối hoặc hỏi lại khi lưu ngữ cảnh. Với hướng dẫn và danh sách, giao diện chỉ giữ câu hỏi, một thông báo ngắn và thứ tự liên kết công khai. Máy chủ đối chiếu liên kết với dữ liệu đang công khai để hiểu các câu như “dự án thứ hai” và “ai phụ trách?”.

Bổ sung chủ đề cho trợ lý trong mục `Chatbot` của `appsettings.json`. Bộ lọc bỏ qua hoa thường, dấu tiếng Việt và coi dấu câu là khoảng cách.

| Cấu hình | Điều kiện chấp nhận |
| --- | --- |
| `AllowedKeywords` | Có ít nhất một từ hoặc cụm từ trọn vẹn trong câu. Ví dụ, “cảm biến” khớp với “CAM BIEN”, còn “lab” không khớp với “collaboration”. |
| `AllowedQuestions` | Khớp cả câu, dùng cho các yêu cầu ngắn như “Các dự án”. |
| `FollowUpQuestions` | Khớp cả câu và có câu hỏi hợp lệ trước đó trong lịch sử. |

Máy chủ trả lời lời chào và từ chối câu ngoài phạm vi như “1 + 1” ngay tại chỗ. Các lượt này không được đưa vào lịch sử gửi cho Gemini. Nếu câu hỏi có từ khóa nhưng yêu cầu việc khác, Gemini được hướng dẫn chỉ trả lời phần liên quan.

Khi chưa có khóa Gemini, trợ lý tra cứu trực tiếp trên RoboLab. Để bật Gemini trên máy phát triển, vào **Manage User Secrets** của dự án trong Visual Studio, thêm khóa `Chatbot:Gemini:ApiKey` vào cấu hình hiện có và khởi động lại ứng dụng. Khi triển khai, đặt biến môi trường `Chatbot__Gemini__ApiKey` hoặc `GEMINI_API_KEY` trên máy chủ. Không ghi khóa vào mã nguồn, JavaScript hoặc `appsettings.json`.

Khi cần tạo câu trả lời, máy chủ gửi cho Gemini câu hỏi và tối đa bốn trích đoạn công khai. Chỉ câu hỏi nối tiếp mới kèm lịch sử, tối đa bốn cặp hỏi đáp. Không nhập thông tin cá nhân vào chat. Mô hình mặc định là [Gemini 3.5 Flash-Lite](https://aistudio.google.com/docs/models/gemini-3.5-flash-lite). Có thể đổi `Chatbot:Gemini:Model` và `Chatbot:Gemini:TimeoutSeconds` trong cấu hình. Nếu API lỗi hoặc quá thời gian chờ mặc định 25 giây, trợ lý thay phần trả lời dở bằng kết quả tra cứu trực tiếp.

Đặt `Chatbot:Enabled` thành `false` để tắt giao diện và API. `POST /Search/Chat` nhận tin nhắn dài tối đa 1.200 ký tự, giới hạn 20 lượt mỗi phút theo địa chỉ IP. Phản hồi mặc định là JSON. Khi trình duyệt yêu cầu `text/event-stream`, mỗi sự kiện `delta` nối thêm văn bản và sự kiện `done` trả về toàn bộ câu trả lời cùng nguồn tham khảo.

Chạy `dotnet run --file tests/ChatTopicChecks.cs` để kiểm tra bộ lọc và lịch sử. Chạy `dotnet run --file tests/GeminiChecks.cs` để kiểm tra cách diễn đạt, phạm vi chủ đề, phân quyền, hội thoại nhiều lượt, nguồn công khai và phản hồi Gemini mô phỏng. Kiểm tra này không cần khóa Gemini hoặc MySQL.

## Liên hệ phòng Lab

Có thể cấu hình `LabContact:Email`, `LabContact:Address` và các liên kết HTTPS `LabContact:Facebook`, `LabContact:GitHub`, `LabContact:LinkedIn`, `LabContact:YouTube` qua môi trường chạy hoặc User Secrets. Biểu mẫu liên hệ được bật khi đã có email đích và cấu hình SMTP. Khi chưa cấu hình SMTP, trang liên hệ vẫn hiển thị địa chỉ email đã công bố và các liên kết tài liệu, dự án.

## Dàn trang bài viết và dự án

Chọn **Dàn trang** ở đầu bảng xem trước để sắp xếp các đoạn văn và ảnh trong phần nội dung. Nhấp đúp vào đoạn văn hoặc ảnh để sửa chữ hoặc chú thích. Kéo ô để di chuyển, kéo góc để thay đổi chiều rộng. Chiều cao tự điều chỉnh theo nội dung. **Một cột** và **Hai cột** xếp lại toàn bộ các ô.

Dùng phím mũi tên để di chuyển ô đang chọn, giữ Shift để đi nhanh hoặc Alt để thay đổi chiều rộng. Enter mở chế độ sửa chữ. Ctrl+Z hoàn tác, Ctrl+Y làm lại, Ctrl+D nhân đôi và Delete xóa ô.

Chọn **Áp dụng** để cập nhật bản xem trước rồi lưu biểu mẫu như thường lệ. **Hủy** bỏ các thay đổi trong lần dàn trang này. Vị trí và định dạng được lưu cùng Markdown. Trên màn hình hẹp và khi in, các ô được đọc từ trên xuống dưới, từ trái sang phải.

## Tạp chí RoboLab

Mở **Tạp chí** từ trang quản trị bài viết để tạo số, chọn bài đã phê duyệt và sắp xếp mục lục. Người có quyền sửa bài viết có thể lưu và xem trước bản nháp. Người có thêm quyền xuất bản có thể công bố số tại `/tap-chi`.

Máy chủ cần Chromium để tạo tệp PDF. Sau khi build, cài trình duyệt Playwright bằng PowerShell:

```powershell
pwsh bin/Debug/net10.0/playwright.ps1 install chromium
```

Chạy lệnh cài đặt bằng tài khoản chạy ứng dụng hoặc cấu hình `PLAYWRIGHT_BROWSERS_PATH` để tài khoản đó truy cập được trình duyệt. Trên máy đã có Microsoft Edge, có thể đặt `MagazinePdf__BrowserChannel=msedge`. PDF chứa ảnh bìa và ảnh bài viết lưu trong thư mục ảnh hoặc tải lên của website. Để xuất ảnh đang đặt trên máy chủ bên ngoài, hãy tải ảnh lên website và cập nhật bài viết trước khi xuất.
