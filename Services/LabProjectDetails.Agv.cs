namespace web_robotics.Services;

public static partial class LabProjectDetails
{
    private static readonly LabProjectSection[] Agv =
    [
        new(
            "muc-tieu-va-tien-do",
            "Bài toán vận chuyển và tiến độ",
            [
                "Trong kho nhỏ, xe phải chuyển hàng giữa khu nhập, lưu trữ và xuất. Khi dời kệ hoặc có thùng hàng chắn lối, nhóm muốn người vận hành chỉ cần cập nhật bản đồ hoặc chọn lại điểm giao. Xe cần nhận đích, tìm lối vòng nếu còn đủ chỗ và báo kết quả cho bộ điều khiển dây chuyền.",
                "Báo cáo ngày 25/11/2026 ghi nhận nhóm đã hoàn thành phần điện, điều khiển thủ công, chạy điểm–điểm, bám quỹ đạo tròn, phần mềm giám sát và Robot Gateway. Động học và bộ lọc EKF đã được chuẩn hóa. SLAM và Nav2 đang tích hợp, còn định vị bằng mã thị giác đã qua bước so sánh thư viện.",
                "Phạm vi thử nghiệm là một xe chạy trên nền phẳng trong nhà, tốc độ tối đa 0,3 m/s. Hồ Dân Bảo phụ trách dự án, cùng Nguyễn Hải Long, Hà Tuấn Đạt và Phạm Hữu Phước."
            ],
            []),
        new(
            "nguyen-mau-va-dieu-khien",
            "Nguyên mẫu và hai tầng điều khiển",
            [
                "Xe dùng truyền động vi sai với hai động cơ DC có encoder và hai bánh cao su chủ động. Bán kính bánh được đưa vào mô hình là 0,035 m, khoảng cách giữa hai bánh khoảng 0,525 m.",
                "STM32 đọc encoder và điều khiển tốc độ động cơ. Raspberry Pi 4 chạy Ubuntu 22.04 và ROS 2 Humble, đảm nhiệm ước lượng chuyển động, dựng bản đồ, dẫn đường và giao tiếp với hệ thống điều phối. IMU 9 trục cung cấp góc hướng từ bộ lọc Madgwick. RPLIDAR C1M1-R2 quét 2D, còn webcam phục vụ nhận diện mã thị giác.",
                "Phần mềm giám sát hiển thị vị trí, quỹ đạo và vận tốc theo thời gian thực. Nhóm giữ các chế độ thủ công, điểm–điểm và bám quỹ đạo tròn để tiếp tục kiểm tra độc lập khả năng điều khiển xe."
            ],
            [
                new("/lab/projects/agv/nguyen-mau-lidar.jpg",
                    "Nguyên mẫu AGV với cảm biến LiDAR đặt trên mặt xe.",
                    "Slide giới thiệu phòng Lab, trang 5")
            ]),
        new(
            "lap-ban-do-va-dan-duong",
            "Dựng bản đồ, định vị và dẫn đường bằng Nav2",
            [
                "Bộ lọc EKF kết hợp tốc độ bánh và góc hướng IMU để tạo odometry liên tục trong hệ tọa độ odom. Khi dựng bản đồ, slam_toolbox ghép dữ liệu quét LiDAR ở độ phân giải 5 cm. Khi vận hành trên bản đồ đã lưu, AMCL đối chiếu dữ liệu quét mới với bản đồ để hiệu chỉnh vị trí robot. Chuỗi hệ tọa độ là map → odom → base_link → laser.",
                "NavFn hoặc Smac 2D được chọn để lập đường đi trên bản đồ. Regulated Pure Pursuit bám đường và giảm tốc khi gần vật cản hoặc gặp khúc cua gấp. Bản đồ chướng ngại cục bộ rộng 3 × 3 m cập nhật theo dữ liệu LiDAR và chừa lề theo kích thước thân xe. Cấu hình thử có tốc độ mục tiêu 0,2 m/s và dung sai đích 0,08 m, 0,1 rad.",
                "Lệnh vận tốc của Nav2 đi qua bộ điều khiển robot để kiểm tra giới hạn và đổi thành tốc độ hai bánh trước khi gửi xuống STM32. Lệnh tạm dừng từ OIA được ưu tiên. Bộ giám sát lệnh được cấu hình dừng xe khi không nhận lệnh mới trong khoảng 0,5 giây."
            ],
            [
                new("/lab/projects/agv/ban-do-slam.png",
                    "Bản đồ SLAM của phòng Lab. Vùng trắng là khu vực trống, đen là vật cản và xám là vùng chưa xác định.",
                    "Slide giới thiệu phòng Lab, trang 6")
            ]),
        new(
            "tich-hop-plc-oia",
            "Gọi xe đến trạm từ PLC và Platform OIA",
            [
                "Robot Gateway hỗ trợ Modbus TCP, OPC UA và VDA 5050. PLC hoặc hệ thống điều phối có thể yêu cầu xe tới trạm theo tên hoặc tọa độ. Cầu nối điều hướng tra tọa độ trạm trong cấu hình, gọi nhiệm vụ NavigateToPose của Nav2 và trả trạng thái qua MQTT.",
                "Người vận hành theo dõi các trạng thái đang đi, đã đến, thất bại và đã hủy. Tọa độ trạm dùng cùng hệ bản đồ với RViz để điểm giao trên OIA khớp với điểm đích của xe. Báo cáo ghi nhận đã xây dựng được gateway. Kiểm thử toàn chu trình cấp liệu với PLC trên dây chuyền thực tế là bước thí điểm tiếp theo."
            ],
            []),
        new(
            "dinh-vi-tai-tram",
            "Định vị tại trạm bằng ArUco và AprilTag",
            [
                "Nhóm thử webcam nhận diện mã đặt ở trạm để hiệu chỉnh vị trí tuyệt đối khi xe đến gần. LiDAR vẫn phụ trách bản đồ và nhận biết vật cản. Kết quả từ mã sẽ dùng để hiệu chỉnh quan hệ map → odom, giữ độ liên tục của odometry khi xe đang chạy.",
                "Trong lượt kiểm tra lại được ghi ở báo cáo dự án, ArUco xử lý nhanh hơn trên Raspberry Pi 4 và có độ rung góc thấp hơn. AprilTag có tỷ lệ nhận diện cao hơn ở giai đoạn 3. Nhóm chọn ArUco để tiếp tục tích hợp và sẽ kiểm tra góc nhìn, khoảng cách đặt mã tại từng trạm.",
                "Các hình dưới đây lấy từ bài khảo sát riêng trong Blog Tuần, cho thấy các nhóm phép đo đã dùng để đối chiếu hai họ mã từ thời gian xử lý đến độ ổn định theo khoảng cách và góc nhìn."
            ],
            [
                new("/lab/projects/agv/marker-aruco-apriltag.png",
                    "Hai mẫu mã thị giác dùng trong khảo sát. ArUco 4×4 ở bên trái và AprilTag 36h11 ở bên phải.",
                    "Blog Tuần về ArUco và AprilTag, trang 3, hình 1"),
                new("/lab/projects/agv/marker-toc-do-xu-ly.jpg",
                    "Phân bố thời gian xử lý từng khung hình của hai thư viện trong bài khảo sát.",
                    "Blog Tuần về ArUco và AprilTag, trang 6, hình 2"),
                new("/lab/projects/agv/marker-ty-le-theo-khoang-cach.jpg",
                    "Tỷ lệ nhận diện của ArUco và AprilTag khi thay đổi khoảng cách từ 0,3 m đến 2 m.",
                    "Blog Tuần về ArUco và AprilTag, trang 7, hình 3"),
                new("/lab/projects/agv/marker-ty-le-theo-goc.jpg",
                    "Tỷ lệ nhận diện của hai thư viện khi thay đổi góc nghiêng từ 0° đến 60°.",
                    "Blog Tuần về ArUco và AprilTag, trang 7, hình 4"),
                new("/lab/projects/agv/marker-do-rung.jpg",
                    "So sánh độ rung tọa độ X, Y và góc xoay khi mã được giữ cố định.",
                    "Blog Tuần về ArUco và AprilTag, trang 8, hình 5"),
                new("/lab/projects/agv/marker-do-phan-tan.png",
                    "Đồ thị phân tán tọa độ 2D của hai thư viện. Hai đồ thị sử dụng thang trục riêng.",
                    "Blog Tuần về ArUco và AprilTag, trang 8, hình 6–7")
            ],
            new LabProjectTable(
                "Kết quả kiểm tra lại trên Raspberry Pi 4, theo báo cáo dự án, mục 3.5",
                ["Chỉ tiêu", "ArUco DICT_4X4_50", "AprilTag tag36h11"],
                [
                    ["Tốc độ xử lý", "22,7 khung/s", "11,3 khung/s"],
                    ["Thời gian phát hiện trên CPU", "20,56 ms", "66,57 ms"],
                    ["Tỷ lệ nhận diện giai đoạn 2", "100%", "100%"],
                    ["Tỷ lệ nhận diện giai đoạn 3", "77,3%", "100%"],
                    ["Độ rung vị trí X và Y (σ)", "0,28 mm và 1,12 mm", "0,34 mm và 0,93 mm"],
                    ["Độ rung góc (σ)", "0,081°", "0,707°"],
                    ["Sai số chiếu lại trung bình", "2,617 px", "3,172 px"]
                ])),
        new(
            "thu-nghiem-a-b",
            "Thử nghiệm đi vòng vật cản từ A đến B",
            [
                "Kịch bản đặt xe ở A, nạp bản đồ đã lưu và gửi đích B từ RViz hoặc MQTT. Thùng carton được đặt sau khi dựng bản đồ để LiDAR phải phát hiện thùng trong lúc xe di chuyển. Hai bên thùng cần còn đủ khoảng hở cho thân xe và lề tránh vật cản.",
                "Khi LiDAR cập nhật vật cản trên bản đồ cục bộ, nhóm đối chiếu lối vòng trên RViz với quỹ đạo xe thực tế. Khi xe báo đã đến B, nhóm đo khoảng cách từ tâm xe tới điểm đích và ghi lại mọi can thiệp thủ công.",
                "Các trị số trong bảng là tiêu chí đề xuất theo báo cáo. Nhóm dự kiến ghi riêng dữ liệu từng lượt, bao gồm sai số dừng, khoảng hở nhỏ nhất, phản ứng khi mất lệnh và tải trên Raspberry Pi."
            ],
            [
                new("/lab/projects/agv/so-do-thu-nghiem-ab.png",
                    "Sơ đồ minh họa đường thẳng A–B bị thùng carton chắn và lối vòng dự kiến.",
                    "Slide Robot AGV, trang 14"),
                new("/lab/projects/agv/demo-agv.jpg",
                    "Ảnh từ slide demo cho thấy xe trong phòng Lab, hình ảnh camera nhận mã trên tường và bản đồ hiển thị trên máy tính.",
                    "Slide giới thiệu phòng Lab, trang 8")
            ],
            new LabProjectTable(
                "Tiêu chí thử nghiệm đề xuất trong báo cáo Robot AGV, mục 3.7",
                ["Hạng mục", "Tiêu chí hoặc cách kiểm tra"],
                [
                    ["Hoàn thành hành trình", "5/5 lượt tới B mà không can thiệp thủ công"],
                    ["Tránh vật cản", "Không chạm thùng, ghi khoảng hở nhỏ nhất"],
                    ["Sai số dừng", "Tâm xe cách B không quá 10 cm"],
                    ["Tạm dừng từ hệ thống điều phối", "Kiểm tra xe dừng và tiếp tục đúng yêu cầu"],
                    ["Mất lệnh vận tốc", "Kiểm tra xe dừng sau khoảng 0,5 giây"],
                    ["Tải xử lý", "Theo dõi CPU, nhiệt độ và tần số quét LiDAR"]
                ])),
        new(
            "han-che-va-huong-phat-trien",
            "Giới hạn và lộ trình thí điểm",
            [
                "LiDAR C1 chỉ quét một mặt phẳng nên có thể bỏ sót vật cản quá thấp, quá cao hoặc đo kém trên bề mặt bóng. Nhóm cũng cần đo ngưỡng quay chậm của động cơ và theo dõi tải xử lý trên Pi 4 khi tích hợp đồng thời nhiều mô-đun.",
                "Bước ưu tiên là thử lặp lại một tuyến giao nhận trong kho nhỏ, đo độ lặp lại của điểm dừng và hoàn thiện hiệu chỉnh với ArUco. Sau đó nhóm dự kiến kiểm tra chu trình gọi xe và phản hồi với PLC thực, rồi bổ sung robot thứ hai để thử điều phối chung qua Platform OIA và VDA 5050.",
                "Việc vận chuyển ở kho lớn hoặc khu cảng có mái che mới là định hướng khảo sát. Các môi trường này cần đánh giá thêm cảm biến và phương án định vị phụ trợ."
            ],
            [])
    ];
}
