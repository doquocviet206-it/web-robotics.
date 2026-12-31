namespace web_robotics.Services;

public static partial class LabProjectDetails
{
    private const string FilmbotImages = "/lab/projects/filmbot/";

    private static readonly LabProjectSection[] Filmbot =
    [
        new(
            "muc-tieu-va-nguyen-mau",
            "Mục tiêu và nguyên mẫu Filmbot",
            [
                "Khi diễn viên di chuyển, người quay cần vừa giữ cỡ cảnh bằng cách thay đổi khoảng cách, vừa chỉnh hướng máy để chủ thể ở đúng vị trí trong khung hình. Filmbot giao hai thao tác đó cho đế xe và gimbal. Người vận hành chọn chủ thể, cỡ cảnh và bố cục, rồi giám sát lượt quay.",
                "Nhóm phát triển từ xe bốn bánh Mecanum của Lab. Bốn động cơ DC có encoder cho phép xe tiến, lùi và dịch ngang. IMU cùng bộ lọc EKF hỗ trợ ước lượng vị trí và hướng tương đối của robot. Thiết bị quay là điện thoại Android trên gimbal DJI RS 3 Mini, còn webcam USB riêng làm đầu vào cho hệ thống theo dõi.",
                "Nguyên mẫu chuyển từ khung nhôm định hình và vỏ mica sang khung sắt và vỏ nhựa. Báo cáo ngày 25/11/2026 ghi nhận xe chạy thủ công, chạy điểm–điểm và bám quỹ đạo tròn biết trước. Hồ Dân Bảo phụ trách cùng Phạm Hữu Phước, Mùi Hoàng Đông và Phạm Nguyễn Minh Trí."
            ],
            [
                new(FilmbotImages + "nguyen-mau-nhin-tu-tren.png",
                    "Góc nhìn từ trên cho thấy đế Mecanum, thân xe và cụm gimbal được lắp trên nguyên mẫu.",
                    "Slide giới thiệu Lab, trang 22")
            ]),
        new(
            "kien-truc-he-thong",
            "Kiến trúc điều khiển và truyền dữ liệu",
            [
                "Raspberry Pi 4 xác thực ứng dụng, quản lý phiên điều khiển và chạy Cinematic Controller. Pi nhận kết quả thị giác từ laptop rồi tính lệnh cấp cao. STM32 đóng vòng điều khiển động cơ, còn gimbal nhận lệnh xoay ngang, nghiêng hoặc dừng qua Bluetooth BLE.",
                "Laptop xử lý luồng webcam trong giai đoạn nguyên mẫu và gửi Target State có dấu thời gian. Luồng xem trước từ điện thoại quay đi thẳng tới thiết bị theo dõi để giảm tải cho Pi. Điện thoại lưu tệp gốc, ứng dụng tải tệp khi ê-kíp cần.",
                "Các mô-đun điều khiển xe, camera và gimbal giao tiếp qua cấu trúc dữ liệu định trước. Việc tách CameraAdapter, Gimbal Driver và Vehicle Driver giúp nhóm thử thiết bị quay khác mà vẫn dùng lại bộ điều phối."
            ],
            [
                new(FilmbotImages + "kien-truc-luong-du-lieu.png",
                    "Sơ đồ phần cứng và luồng dữ liệu nối ứng dụng, điện thoại quay, laptop xử lý Vision, webcam, Pi và STM32.",
                    "Báo cáo Filmbot, Hình 1")
            ],
            new LabProjectTable(
                "Các kênh truyền dữ liệu trong báo cáo",
                ["Kênh", "Thiết bị tham gia", "Dữ liệu và phương án"],
                [
                    ["Điều khiển", "Ứng dụng ↔ Raspberry Pi 4", "Lệnh và trạng thái xe. UDP có CRC16, số thứ tự, xác nhận và phiên điều khiển."],
                    ["Xe", "Raspberry Pi 4 ↔ STM32", "Lệnh vận tốc, tư thế ước lượng, IMU và trạng thái qua kênh tích hợp sẵn trên xe."],
                    ["Gimbal", "Raspberry Pi 4 ↔ DJI RS 3 Mini", "Xoay, nghiêng, dừng và trạng thái kết nối qua BLE."],
                    ["Thị giác", "Webcam → Laptop → Raspberry Pi 4", "Laptop xử lý khung hình, rồi gửi thông tin chủ thể, độ tin cậy và khoảng cách có dấu thời gian."],
                    ["Video và tệp", "Điện thoại quay → Thiết bị theo dõi", "Xem trước qua WebRTC, xem lại hoặc lấy tệp gốc qua HTTP(S) hỗ trợ Range."]
                ])),
        new(
            "ung-dung-va-gimbal",
            "Ứng dụng điều khiển, xem hình và gimbal",
            [
                "Ứng dụng Windows và Android cho phép lái xe thủ công, theo dõi vận tốc và quỹ đạo, chọn chế độ quay và chủ thể. Một Operator giữ quyền điều khiển chuyển động tại mỗi thời điểm. Các thiết bị ở vai trò Observer có thể theo dõi hình ảnh và trạng thái, để người phụ trách nội dung xem bố cục trong khi Operator giám sát xe.",
                "Ê-kíp có thể chụp ảnh, bắt đầu hoặc dừng video từ xa. Media Gallery hiển thị hình thu nhỏ và cho phép xem lại khi điện thoại quay xác nhận tệp đã hoàn tất. Người dùng chỉ chuyển bản gốc của cảnh cần lưu.",
                "Chế độ Lock để gimbal tự ổn định hướng khi thân xe xoay. Ở chế độ Gimbal-only Tracking đã hoàn thành ở mức thử nghiệm, xe đứng yên và gimbal xoay, nghiêng theo sai lệch vị trí của chủ thể trong ảnh. Bộ lệnh BLE đã dùng trong nguyên mẫu hỗ trợ điều khiển tốc độ, còn đặt hoặc đọc góc tuyệt đối là giới hạn cần làm rõ."
            ],
            [
                new(FilmbotImages + "ung-dung-chon-vai-tro.png",
                    "Màn hình bản ứng dụng tháng 10, nơi người dùng chọn thiết bị điều khiển hoặc thiết bị phát hình.",
                    "Blog Tuần, Phát triển streaming FPV và phân quyền trên phần mềm điều khiển, trang 4")
            ]),
        new(
            "thi-giac-va-uoc-luong-khoang-cach",
            "Ước lượng khoảng cách từ một webcam",
            [
                "Theo mục 3.4 của báo cáo Filmbot, hệ thống AI Vision trên laptop phát hiện người trong luồng webcam. Người vận hành chọn một diễn viên trên màn hình, sau đó bộ theo dõi dùng mép dưới khung bao làm vị trí gần điểm chân chạm sàn. Chiều cao và góc nghiêng của webcam cùng các thông số nội tại cho phép quy đổi điểm ảnh đó thành khoảng cách và góc lệch tương đối so với robot.",
                "Với h là chiều cao webcam, α là góc nghiêng, vᵦ là hàng điểm ảnh dưới cùng của khung bao và fᵧ, cᵧ là tham số camera theo phương dọc, báo cáo mô tả khoảng cách d = h / tan(α + arctan((vᵦ − cᵧ) / fᵧ)). Góc lệch ngang được tính từ tâm khung bao, tâm ảnh và tiêu cự theo phương ngang.",
                "Kết quả gửi về Pi gồm vị trí chủ thể trong ảnh, độ tin cậy bám, khoảng cách, cờ hợp lệ, mã khung hình và dấu thời gian. Pi kiểm tra tuổi và tính hợp lệ của dữ liệu trước khi điều khiển. Phép đo phụ thuộc vào tư thế webcam đã hiệu chuẩn và giả định sàn phẳng. Khi chân bị che hoặc camera đổi góc mà chưa cập nhật cấu hình, kết quả cần được loại khỏi vòng điều khiển."
            ],
            []),
        new(
            "follow-va-bo-cuc",
            "Xe giữ khoảng cách, gimbal giữ bố cục",
            [
                "Ở chế độ Follow, Operator đặt khoảng cách D và vị trí mong muốn của diễn viên trong khung hình. Ví dụ trong slide dùng D = 3 m và bố cục một phần ba bên trái. Xe tiến hoặc lùi theo sai lệch giữa khoảng cách đo được và D, với một vùng chết quanh D để giảm dao động. Bánh Mecanum cho phép xe tịnh tiến theo nhiều hướng trong khi thân xe xoay để webcam giữ diễn viên trong vùng quan sát.",
                "Gimbal xoay hoặc nghiêng theo sai lệch giữa vị trí của diễn viên trong ảnh và bố cục đã chọn. Ê-kíp đối chiếu bằng hình từ điện thoại quay vì webcam theo dõi và máy quay có thể khác góc nhìn.",
                "Bộ điều khiển giới hạn vận tốc, gia tốc và khoảng cách tối thiểu tới người. Xe dừng khi mất dấu, khoảng cách không hợp lệ, dữ liệu Vision quá hạn hoặc không còn phiên Operator hợp lệ. Khi mất dấu, Operator xác nhận lại chủ thể trước khi chạy tiếp."
            ],
            [
                new(FilmbotImages + "vong-dieu-khien-follow.png",
                    "Vòng điều khiển Follow từ dữ liệu webcam đến lệnh chuyển động của xe và lệnh hiệu chỉnh gimbal.",
                    "Báo cáo Filmbot, Hình 3"),
                new(FilmbotImages + "follow-khoang-cach-muc-tieu.png",
                    "Minh họa từ trên xuống cho một cảnh đi bộ, với khoảng cách mục tiêu 3 m làm ví dụ.",
                    "Slide Filmbot, trang 5"),
                new(FilmbotImages + "bo-cuc-mot-phan-ba.png",
                    "Bố cục đặt diễn viên ở một phần ba bên trái để giữ khoảng trống cho bối cảnh.",
                    "Slide Filmbot, trang 6")
            ]),
        new(
            "demo-va-danh-gia",
            "Thử nghiệm, kết quả và tiêu chí đánh giá",
            [
                "Buổi trình diễn Follow dùng một diễn viên đi chậm trong khu vực có giám sát. Kịch bản bắt đầu với việc nhận quyền Operator và chọn diễn viên, sau đó đặt khoảng cách và bố cục, bật ghi hình rồi cho xe bám theo. Cuối lượt thử, ê-kíp kiểm tra phản ứng dừng, xem lại cảnh quay và đối chiếu nhật ký theo mã khung hình.",
                "Báo cáo ghi nhận trình diễn được chế độ Follow với xe và gimbal phối hợp. Các tiêu chí đánh giá gồm sai số giữ khoảng cách, sai lệch bố cục, độ trễ hiệu chỉnh của gimbal và phản ứng dừng khi mất dấu. Báo cáo nêu cách đối chiếu với video và nhật ký. Phần kết quả chưa công bố các trị số định lượng.",
                "Nguyên mẫu dùng odometry tương đối và thử với một diễn viên. Báo cáo ghi nhận các giới hạn khi chủ thể bị che khuất, đi nhanh, khi có nhiều người trong khung hình và khi Wi-Fi gián đoạn. Các lượt thử gần người cần giám sát trực tiếp. STM32 có cơ chế dừng cấp thấp để giảm phụ thuộc vào Wi-Fi."
            ],
            [
                new(FilmbotImages + "khung-hinh-demo-follow.jpeg",
                    "Khung hình từ video trình diễn tại Lab cho thấy robot, màn hình laptop xử lý thị giác và thiết bị theo dõi.",
                    "Slide giới thiệu Lab, trang 24")
            ],
            new LabProjectTable(
                "Tiêu chí nghiệm thu theo báo cáo Filmbot, mục 3.7",
                ["Hạng mục", "Cách thử", "Tiêu chí"],
                [
                    ["Lái xe và quyền điều khiển", "Dùng ứng dụng Windows hoặc Android, kết nối thêm thiết bị quan sát.", "Xe chạy đúng lệnh, cập nhật trạng thái và chỉ nhận lệnh chuyển động từ Operator hợp lệ."],
                    ["Ghi hình và xem lại", "Xem trực tiếp, chụp hoặc quay, kết thúc và mở Media Gallery.", "Preview hiển thị liên tục và video đã ghi phát được từ Gallery."],
                    ["Vision và gimbal", "Chọn một diễn viên, theo dõi khoảng cách và thử gimbal khi xe đứng yên.", "Có kết quả đo hợp lệ, gimbal bám người và điều chỉnh bố cục."],
                    ["Follow và phản ứng dừng", "Diễn viên đi chậm rồi dừng, sau đó tạo tình huống mất dấu.", "Xe bám quanh khoảng cách đặt, duy trì bố cục và dừng theo chính sách an toàn."]
                ])),
        new(
            "huong-phat-trien",
            "Các đường máy đang nghiên cứu",
            [
                "Orbit 360° nhằm cho xe đi vòng quanh chủ thể với máy quay hướng vào tâm. Dolly In/Out nhằm tạo chuyển động tiến hoặc lùi êm để thay đổi cỡ cảnh. Parallel Tracking dành cho cảnh xe chạy song song với diễn viên, còn Waypoint Record/Replay hướng đến ghi và phát lại đường máy qua nhiều mốc.",
                "Quỹ đạo tròn biết trước đã chạy trên nền tảng xe. Chế độ quay Orbit phối hợp hướng ngắm gimbal, Dolly, Parallel Tracking và phát lại đường máy là các hạng mục nghiên cứu tiếp theo.",
                "Nhóm dự kiến đánh giá lại log buổi demo, đưa khâu xử lý Vision lên xe và thử camera stereo hoặc chiều sâu. Gimbal có SDK và phản hồi góc, định vị thị giác hoặc SLAM và tránh vật cản là các hướng nâng cấp. Slide giới thiệu Lab còn đề xuất dùng xe thu hình tại địa điểm để dựng bối cảnh 3D và thử góc máy trên kính VR."
            ],
            [
                new(FilmbotImages + "quy-dao-orbit.png",
                    "Quỹ đạo Orbit đề xuất với xe đi quanh sản phẩm và giữ máy quay hướng vào sản phẩm.",
                    "Slide Filmbot, trang 17"),
                new(FilmbotImages + "quy-dao-dolly.png",
                    "Dolly In/Out thay đổi cỡ cảnh bằng chuyển động tiến gần hoặc lùi xa.",
                    "Slide Filmbot, trang 18"),
                new(FilmbotImages + "quy-dao-chay-song-song.png",
                    "Minh họa đường xe và đường diễn viên song song trong chế độ Parallel Tracking.",
                    "Slide Filmbot, trang 19"),
                new(FilmbotImages + "quy-dao-ghi-phat-lai.png",
                    "Đường máy qua ba mốc A, B và C trong phương án ghi và phát lại quỹ đạo.",
                    "Slide Filmbot, trang 20")
            ])
    ];
}
