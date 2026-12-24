using web_robotics.Models;

namespace web_robotics.Services;

public static class LabBlogContent
{
    private const string Agv = "Robot AGV";
    private const string Filmbot = "Xe quay phim tự hành";
    private const string Oia = "Platform OIA";
    private const string Bao = "Hồ Dân Bảo";
    private const string BaoAndTu = "Hồ Dân Bảo, Nguyễn Đức Anh Tú";
    private const string LongAndDat = "Nguyễn Hải Long, Hà Tuấn Đạt";
    private const string Phuoc = "Phạm Hữu Phước";
    private const string Tri = "Phạm Nguyễn Minh Trí";

    private const string Embedded = "Phần cứng & Điện tử Nhúng";
    private const string Control = "Điều khiển & Động lực học";
    private const string Protocols = "Giao thức & Tích hợp hệ thống";
    private const string Vision = "AI & Robot Vision";
    private const string Navigation = "SLAM & Điều hướng";
    private const string Ros = "ROS & Middleware";

    public static List<KnowledgeArticle> GetArticles() =>
    [
        Article("ground-plane-estimation", "Ước lượng khoảng cách bằng Ground Plane Estimation",
            Vision, "Nâng cao", Tri, "25/11/2026", 5,
            "Thiết kế phép đo khoảng cách từ một camera đơn bằng cách tìm giao điểm của tia nhìn với mặt sàn.",
            """
            Hệ thống lấy tâm hộp phát hiện để đo độ lệch bố cục và dùng trung điểm cạnh dưới làm xấp xỉ vị trí chân. Hai đại lượng được xử lý riêng vì giữ chủ thể trong khung hình và ước lượng khoảng cách là hai bài toán khác nhau.

            Từ pixel chân đã hiệu chỉnh méo, nhóm dùng thông số nội tại để dựng tia nhìn rồi chuyển tia sang hệ tọa độ mặt sàn. Giao điểm với sàn cho vị trí tương đối. Khi chân bị che, tia gần song song với mặt sàn hoặc góc camera chưa được cập nhật sau khi gimbal dịch chuyển, phép đo cần được đánh dấu không hợp lệ.
            """, Filmbot, "Camera đơn", "Hiệu chuẩn camera"),
        Article("uoc-luong-khoang-cach-camera", "Khảo sát phương pháp ước lượng khoảng cách với camera",
            Vision, "Trung cấp", Tri, "20/11/2026", 4,
            "So sánh ba cách suy ra khoảng cách từ camera đơn cho xe quay phim tự hành và chọn phương án thử nghiệm đầu tiên.",
            """
            Báo cáo so sánh ước lượng theo chiều cao giả định của người, giao tia nhìn với mặt sàn và mô hình độ sâu đơn ảnh. Cách thứ nhất nhạy với vóc dáng và tư thế. Mô hình độ sâu có thêm chi phí tính toán và cần kiểm tra độ chính xác khoảng cách theo đơn vị thực.

            Nhóm chọn phép chiếu xuống mặt sàn cho thử nghiệm đầu tiên vì có thể hiệu chuẩn và đối chiếu trực tiếp. Luồng dự kiến giới hạn ở một chủ thể, theo dõi qua các khung hình và đánh dấu các trường hợp chân bị che hoặc khuất khỏi ảnh.
            """, Filmbot, "Camera đơn", "Theo dõi chủ thể"),
        Article("slam-amcl-thuc-nghiem", "Thực nghiệm định vị AMCL và mô hình hóa AGV trên ROS 2",
            Navigation, "Chuyên sâu", LongAndDat, "11/11/2026", 8,
            "Triển khai định vị AMCL trên bản đồ tĩnh, khảo sát tham số bộ lọc hạt và chuẩn hóa giao diện của mô hình AGV.",
            """
            Nhóm lưu lưới chiếm chỗ từ SLAM Toolbox thành cặp tệp PGM và YAML, rồi nạp bản đồ để AMCL hoạt động độc lập với tiến trình dựng bản đồ. Thực nghiệm xem xét khả năng hội tụ sau khi cấp tư thế ban đầu có sai số và ghi lại các tham số vận hành của bộ lọc hạt.

            Báo cáo cũng tham số hóa hình học robot vi sai, tích hợp cảm biến trong mô hình ROS 2, thống nhất cây TF và các topic. Những giao diện này là đầu vào cho bước tích hợp điều hướng của dự án.
            """, Agv, "AMCL", "ROS 2", "LiDAR"),
        Article("slam-mo-phong-agv", "Thiết lập môi trường mô phỏng SLAM cho robot AGV",
            Navigation, "Nâng cao", LongAndDat, "04/11/2026", 6,
            "Thiết lập mô hình robot vi sai, bản quét LiDAR và cây TF để dựng bản đồ và thử định vị trong mô phỏng.",
            """
            Robot mô phỏng cung cấp odometry từ chuyển động bánh xe và bản quét LiDAR 2D. Các phép biến đổi TF nối hệ tọa độ bản đồ, odometry, thân xe và cảm biến để những dữ liệu này được xử lý trong cùng hệ quy chiếu.

            Báo cáo mô tả hai bước kiểm tra. SLAM Toolbox ghép bản quét để dựng và lưu bản đồ. Sau đó AMCL nạp bản đồ vừa tạo để ước lượng tư thế. Tài liệu ghi lại các giới hạn của mô phỏng và các bước cần kiểm tra trước khi chuyển sang phần cứng.
            """, Agv, "SLAM Toolbox", "AMCL", "Gazebo", "ROS 2"),
        Article("nguyen-ly-gimbal", "Phần cứng và nguyên lý ổn định của gimbal ba trục",
            Embedded, "Cơ bản", "Mùi Hoàng Đông", "30/10/2026", 7,
            "Tổng quan ba trục pan, tilt, roll và cách vòng điều khiển kín giữ hướng camera ổn định.",
            """
            Gimbal kết hợp khung cơ khí, động cơ không chổi than, IMU, encoder và bộ điều khiển. Bộ điều khiển liên tục so sánh tư thế đo được với tư thế đặt để điều chỉnh mô-men trên từng trục.

            Tài liệu giải thích hệ tọa độ thân xe và hệ tọa độ thế giới, chế độ Follow và Lock, cùng sự khác nhau giữa đặt góc và đặt tốc độ quay. Việc cân bằng tải trước khi vận hành giúp giảm mô-men giữ và hạn chế rung.
            """, Filmbot, "Gimbal", "BLDC", "IMU"),
        Article("tay-cam-bluetooth", "Tích hợp tay cầm Bluetooth cho xe quay phim tự hành",
            Embedded, "Nâng cao", Phuoc, "23/10/2026", 6,
            "Báo cáo tích hợp tay cầm trên Windows, Android và Raspberry Pi, cùng quá trình thống nhất luồng lệnh tới xe.",
            """
            Báo cáo ghi lại việc chuyển mã Android sang Java và tiếp nhận đầu vào Xbox 360 trên Windows và máy tính bảng. Chuyển động từ cần analog được chuẩn hóa trước khi đưa tới luồng điều khiển xe Mecanum.

            Nhóm kiểm tra cầu nối UDP và cổng UART giữa máy điều khiển và robot, đồng thời đóng gói việc đọc tay cầm GameSir trên Raspberry Pi thành dịch vụ. Phần kiểm thử xem xét khả năng vận hành đồng thời với luồng video FPV.
            """, Filmbot, "Bluetooth", "Gamepad", "Raspberry Pi", "ROS 2"),
        Article("tich-hop-gimbal", "Tích hợp gimbal DJI RS 3 Mini vào xe quay phim tự hành",
            Control, "Nâng cao", Phuoc, "15/10/2026", 5,
            "Báo cáo tách phần mềm điều khiển thành các mô-đun, tích hợp gimbal ba trục và thử chế độ bám chủ thể.",
            """
            Nhóm tách các thành phần camera, điều khiển, mạng và truyền hình ảnh ra khỏi Activity Android ban đầu. Cơ chế Master/Viewer giao quyền lái cho một thiết bị và giữ các thiết bị còn lại ở chế độ xem FPV để giảm xung đột lệnh.

            Báo cáo mô tả các thao tác điều khiển gimbal từ ứng dụng, việc phối hợp cách quay camera với chuyển động của xe và các bài kiểm tra độ ổn định của truyền hình ảnh và điều khiển.
            """, Filmbot, "Gimbal", "DJI RS 3 Mini", "FPV"),
        Article("streaming-fpv-phan-quyen", "Truyền video FPV và phân vai điều khiển xe quay phim",
            Ros, "Nâng cao", Phuoc, "10/10/2026", 5,
            "Tách vai trò Streamer và Controller trong ứng dụng và xử lý việc chuyển camera, ghi MP4 khi robot đang truyền video.",
            """
            Ứng dụng phân biệt thiết bị phát hình và thiết bị lái hoặc giám sát FPV. Máy tính và máy tính bảng đồng bộ lệnh điều khiển xe Mecanum qua UDP, còn hệ thống ROS 2 cung cấp phản hồi vận tốc.

            Nhóm chỉnh vòng đời CameraX để giảm gián đoạn khi chuyển camera trước và sau, tách các luồng chụp ảnh, ghi MP4 và phát hình, đồng thời bỏ những khung hình cũ trong hàng đợi để giảm độ trễ khi lái.
            """, Filmbot, "FPV", "CameraX", "Mecanum", "ROS 2"),
        Article("aruco-apriltag", "So sánh ArUco và AprilTag cho định vị robot AGV",
            Vision, "Chuyên sâu", "Nguyễn Hải Long", "02/10/2026", 10,
            "Thực nghiệm độ ổn định và tốc độ của ArUco và AprilTag khi thay đổi khoảng cách, góc quan sát và ánh sáng.",
            """
            Với camera đã hiệu chuẩn, hệ thống nhận dạng mốc quang học và dùng chuỗi biến đổi từ mốc qua camera đến thân xe để suy ra tư thế robot trong bản đồ. Kết quả được đóng gói dưới dạng tư thế có hiệp phương sai trên ROS 2.

            Trong cấu hình thử nghiệm, ArUco xử lý khung hình nhanh hơn, còn AprilTag ổn định hơn ở một số điều kiện khó. Báo cáo cung cấp quy trình kiểm thử, số liệu cho từng điều kiện và phân tích độ dao động trước khi đưa kết quả vào bộ lọc định vị.
            """, Agv, "ArUco", "AprilTag", "ROS 2", "Hiệu chuẩn camera"),
        Article("vda-5050", "Giao thức VDA 5050 cho điều phối đội xe AGV và AMR",
            Protocols, "Nâng cao", Bao, "26/09/2026", 7,
            "Giải thích cách hệ thống điều phối và xe tự hành trao đổi lộ trình, hành động và trạng thái qua MQTT.",
            """
            Bản tin order mô tả lộ trình dưới dạng nút và cạnh. Các hành động gắn với lộ trình được theo dõi bằng trạng thái thực thi, còn bản tin state và visualization cung cấp dữ liệu cho điều phối và giám sát.

            Bài viết minh họa trình tự giao nhiệm vụ, báo tiến độ và khai báo khả năng của xe qua factsheet. Phần triển khai đánh giá cách chuyển bản tin chuẩn thành nhiệm vụ nội bộ của robot AGV và những điểm cần nhất quán giữa các thiết bị.
            """, Oia, Agv, "VDA 5050", "MQTT", "Điều phối đội xe"),
        Article("mqtt", "Giao thức MQTT cho hệ thống tự động hóa và IoT",
            Protocols, "Trung cấp", Bao, "18/09/2026", 6,
            "Mô hình publish/subscribe, các mức QoS và cơ chế duy trì thông tin giữa thiết bị, hệ điều phối và nền tảng.",
            """
            Trong MQTT, thiết bị gửi bản tin theo topic tới broker để các bên đăng ký nhận dữ liệu. Bài viết giải thích cách thiết kế hệ thống topic, ba mức QoS và sự đánh đổi giữa độ tin cậy, lưu lượng và thời gian xử lý.

            Các cơ chế retained message, phiên kết nối và Last Will được đặt trong bối cảnh giám sát AGV. Tài liệu cũng trình bày xác thực, bảo mật đường truyền và phân quyền topic khi đưa nhiều thiết bị vào cùng hệ thống.
            """, Oia, Agv, "MQTT", "IoT", "Publish/subscribe"),
        Article("opc-ua", "OPC UA và mô hình thông tin cho tích hợp công nghiệp",
            Protocols, "Nâng cao", Bao, "09/09/2026", 6,
            "Khảo sát OPC UA từ không gian địa chỉ và dịch vụ kết nối đến khả năng đưa dữ liệu robot vào nền tảng tích hợp.",
            """
            OPC UA biểu diễn thiết bị và biến đo thành các nút có kiểu và quan hệ trong không gian địa chỉ. Ứng dụng khách có thể duyệt, đọc hoặc đăng ký thay đổi dữ liệu theo mô hình đã công bố.

            Bài viết mô tả trình tự kết nối, các tùy chọn xác thực và bảo mật, rồi so sánh thông tin được mô hình hóa bằng OPC UA với dữ liệu thanh ghi Modbus. Đây là cơ sở để cân nhắc lớp kết nối giữa AGV và Platform OIA.
            """, Oia, Agv, "OPC UA", "Mô hình thông tin", "Tự động hóa công nghiệp"),
        Article("dong-hoc-mecanum", "Mô hình toán và động học robot bốn bánh Mecanum",
            Control, "Chuyên sâu", Bao, "05/09/2026", 7,
            "Mô hình robot Mecanum cho phép điều khiển tịnh tiến dọc, ngang và quay độc lập trong mặt phẳng.",
            """
            Bài viết xuất phát từ hướng lăn của từng bánh để xây dựng động học ngược, chuyển vận tốc thân xe thành tốc độ đặt cho bốn bánh. Động học thuận đi theo chiều ngược lại để ước lượng chuyển động thân xe từ tốc độ đo.

            Mô hình còn xét biến đổi sang hệ tọa độ thế giới, lực và mô-men ở các bánh, cũng như sai số khi tích phân odometry. Cấu trúc điều khiển dùng vòng tốc độ riêng cho từng bánh trong ứng dụng xe quay phim.
            """, Filmbot, "Mecanum", "Động học", "Odometry"),
        Article("dong-hoc-vi-sai", "Mô hình toán và động học robot vi sai",
            Control, "Chuyên sâu", Bao, "27/08/2026", 8,
            "Xây dựng mô hình cho AGV hai bánh chủ động từ ràng buộc lăn đến động học thuận, động học ngược và điều khiển.",
            """
            Theo giả thiết lăn không trượt, hai bánh xác định vận tốc tiến và vận tốc quay của thân xe. Bài viết giải thích tâm quay tức thời, ràng buộc không thể dịch ngang và cách dùng động học ngược để tạo tốc độ đặt cho từng bánh.

            Tài liệu phát triển tiếp phép tích phân odometry, mô hình động cơ DC và kiến trúc điều khiển hai tầng. Vòng trong bám tốc độ bánh, còn vòng ngoài chọn chuyển động để bám vị trí hoặc quỹ đạo.
            """, Agv, "Differential Drive", "Động học", "Odometry"),
        Article("dong-co-dc-servo", "Điều khiển tốc độ động cơ DC servo bằng phản hồi PID",
            Control, "Nâng cao", Bao, "21/08/2026", 7,
            "Bài 3 của chuỗi truyền động AGV, nối mô hình động cơ, đo encoder và vòng điều khiển tốc độ trên STM32F407.",
            """
            Bài viết biểu diễn động cơ bằng mô hình bậc nhất và lấy tốc độ từ chênh lệch số xung encoder. Từ nền tảng PID số, nhóm chọn cấu hình PI có trọng số giá trị đặt và cơ chế chống bão hòa cho vòng tốc độ của nguyên mẫu.

            Trong ngắt định thời, bộ điều khiển đọc encoder, lọc tốc độ, tính đầu ra và cập nhật PWM. Báo cáo cũng giải thích cách máy tính chủ gửi tốc độ đặt và nhận lại dữ liệu phản hồi của bánh xe.
            """, Agv, "DC servo", "PID", "Encoder", "STM32"),
        Article("encoder", "Encoder và các phương pháp đọc tốc độ bánh xe",
            Embedded, "Nâng cao", Bao, "14/08/2026", 7,
            "Bài 2 của chuỗi truyền động AGV, trình bày cách đọc xung encoder và chuyển thành tốc độ phục vụ điều khiển và odometry.",
            """
            Với encoder gia tăng, hai tín hiệu vuông pha cho biết số bước dịch chuyển và chiều quay. Bài viết giải thích độ phân giải, chế độ đếm xung và cách lấy chênh lệch bộ đếm khi số đếm đi qua ngưỡng tràn.

            Các phương pháp đo tốc độ dựa trên số xung trong cửa sổ thời gian hoặc thời gian giữa các xung được so sánh theo dải tốc độ. Kết quả được lọc trước khi đưa vào vòng điều khiển và tính quãng đường.
            """, Agv, "Encoder", "STM32", "Odometry"),
        Article("dong-co-dc", "Động cơ DC và các phương pháp điều khiển",
            Control, "Trung cấp", Bao, "06/08/2026", 7,
            "Bài 1 của chuỗi truyền động AGV, trình bày mô hình động cơ DC, cầu H và PWM hai chiều.",
            """
            Bài viết liên hệ điện áp, dòng điện, mô-men và tốc độ để xây dựng mô hình động cơ từ phần điện và phần cơ. Đặc tuyến tốc độ–mô-men cho thấy tốc độ thay đổi ra sao khi tải tăng.

            Phần triển khai mô tả cách cầu H đổi chiều và cách thay đổi hệ số lấp đầy PWM để điều chỉnh điện áp trung bình. Ví dụ trên STM32F407 minh họa giao tiếp giữa bộ điều khiển và mạch công suất cho hai chiều quay.
            """, Agv, "Động cơ DC", "PWM", "STM32"),
        Article("modbus", "Modbus RTU và Modbus TCP trong tự động hóa",
            Protocols, "Trung cấp", Bao, "31/07/2026", 6,
            "Giải thích mô hình thanh ghi và sự khác nhau giữa truyền nối tiếp Modbus RTU và Modbus TCP qua mạng Ethernet.",
            """
            Modbus quy ước các vùng dữ liệu và mã chức năng để thiết bị đọc hoặc ghi điểm vào, điểm ra và thanh ghi. Ví dụ một yêu cầu đọc thanh ghi giúp đối chiếu cấu trúc lệnh với phần dữ liệu phản hồi.

            Tài liệu so sánh khung RTU trên đường nối tiếp với thông điệp TCP và nêu các lưu ý về địa chỉ, thời gian chờ, cách biểu diễn dữ liệu nhiều thanh ghi và khả năng kết nối thiết bị công nghiệp với hệ thống AGV.
            """, Agv, "Modbus", "RS-485", "Ethernet"),
        Article("timer-stm32", "Bộ định thời STM32 trong điều khiển robot AGV",
            Embedded, "Nâng cao", Bao, "22/07/2026", 7,
            "Giải thích cách timer đảm nhiệm ba việc khác nhau trong truyền động AGV: phát PWM, đọc encoder và gọi vòng điều khiển đúng chu kỳ.",
            """
            Tài liệu đi từ bộ chia tần và bộ đếm đến các chế độ output compare, input capture và PWM. Phần timer nâng cao giải thích đầu ra bù và thời gian chết giữa các xung điều khiển.

            Ví dụ STM32 dùng timer phát PWM cho mạch công suất, timer ở chế độ encoder để đếm xung vuông pha và ngắt định kỳ để chạy bộ điều khiển tốc độ. Tác giả lưu ý việc dùng đúng chu kỳ mẫu và xử lý tràn bộ đếm.
            """, Agv, "STM32", "Timer", "PWM", "Encoder"),
        Article("bo-loc-ekf", "Bộ lọc Kalman mở rộng cho robot AGV vi sai",
            Navigation, "Chuyên sâu", Bao, "16/07/2026", 8,
            "Phân tích cách robot dùng chuyển động từ encoder và hướng từ IMU trong một bộ ước lượng trạng thái EKF.",
            """
            EKF dự báo tư thế từ mô hình chuyển động vi sai, tuyến tính hóa quanh trạng thái hiện tại và hiệu chỉnh hướng khi nhận được đo đạc IMU. Các ma trận nhiễu xác định mức tin cậy tương đối của mô hình và dữ liệu cảm biến.

            Báo cáo phân tích việc đồng bộ mốc thời gian, chuẩn hóa sai số góc và xử lý độ không chắc chắn. Đo hướng giúp giảm sai số quay nhưng vẫn cần một nguồn vị trí tuyệt đối để hạn chế sai số dịch chuyển tích lũy.
            """, Agv, "EKF", "IMU", "Odometry", "Hợp nhất cảm biến"),
        Article("bo-dieu-khien-pid", "Bộ điều khiển PID và ứng dụng trên robot AGV",
            Control, "Trung cấp", Bao, "07/07/2026", 7,
            "Trình bày vai trò của P, I, D và các lựa chọn triển khai PID số cho vòng tốc độ và bám quỹ đạo.",
            """
            Phần P phản ứng với sai số tức thời, I tích lũy sai số để xử lý lệch xác lập và D phụ thuộc tốc độ biến thiên. Bài viết chỉ ra sự đánh đổi giữa đáp ứng nhanh, dao động, nhiễu và độ vọt lố.

            Khi triển khai số, tài liệu khảo sát chu kỳ lấy mẫu, lọc thành phần vi phân và chống bão hòa tích phân. Các ví dụ AGV bao gồm bám tốc độ bánh và kiến trúc điều khiển tầng dùng trong bám quỹ đạo.
            """, Agv, "PID", "Điều khiển số", "Điều khiển tầng"),
        Article("imu-madgwick", "IMU và bộ lọc Madgwick để ước lượng hướng",
            Navigation, "Nâng cao", Bao, "01/07/2026", 7,
            "Kết hợp con quay hồi chuyển, gia tốc kế và từ kế để ước lượng tư thế robot theo biểu diễn quaternion.",
            """
            Con quay hồi chuyển cung cấp chuyển động góc tức thời nhưng tích lũy sai số theo thời gian. Gia tốc kế và từ kế cung cấp tham chiếu để Madgwick hiệu chỉnh ước lượng. Bài viết so sánh cấu hình sáu trục và chín trục, cùng vai trò của hệ số hiệu chỉnh.

            Ví dụ ROS 2 công bố tư thế qua bản tin IMU và có bước hiệu chuẩn từ kế. Nhóm phân tích nhiễu từ trong nhà xưởng, sai lệch hướng khi robot đứng yên và việc khai báo độ không chắc chắn khi đưa dữ liệu vào EKF.
            """, Agv, "IMU", "Madgwick", "ROS 2", "Quaternion"),
        Article("fieldbus", "Fieldbus trong hệ thống điều khiển công nghiệp",
            Protocols, "Trung cấp", BaoAndTu, "26/06/2026", 7,
            "Khảo sát lớp mạng hiện trường kết nối PLC, cảm biến và cơ cấu chấp hành trong hệ thống tự động.",
            """
            Fieldbus cho phép nhiều thiết bị hiện trường chia sẻ một đường truyền dữ liệu số. Bài viết so sánh các cách phân quyền truy cập đường truyền và những khác biệt thực tế giữa các họ như PROFIBUS, CANopen và Modbus RTU.

            Phần triển khai đối chiếu Fieldbus với tín hiệu analog 4–20 mA về dây dẫn, chẩn đoán và tương thích thiết bị. Tài liệu cũng đặt các mạng hiện trường nối tiếp trong bối cảnh chuyển sang Industrial Ethernet.
            """, Agv, "Fieldbus", "PLC", "Mạng công nghiệp"),
        Article("ethernet-cong-nghiep", "Ethernet công nghiệp trong hệ thống điều khiển",
            Protocols, "Nâng cao", BaoAndTu, "19/06/2026", 8,
            "So sánh EtherCAT, PROFINET và EtherNet/IP theo cơ chế trao đổi dữ liệu và yêu cầu thời gian thực.",
            """
            Bài viết giải thích vì sao điều khiển công nghiệp quan tâm đến độ trễ dự đoán được và đồng bộ thời gian. Sau phần lớp vật lý và cấu trúc khung, tài liệu so sánh cách EtherCAT, PROFINET và EtherNet/IP truyền dữ liệu chu kỳ.

            Việc chọn giao thức phụ thuộc vào yêu cầu đồng bộ, hệ sinh thái thiết bị, kiến trúc mạng và độ phức tạp bảo trì. Báo cáo cũng nêu các lưu ý phòng thủ về phân đoạn và quản lý mạng công nghiệp.
            """, Agv, "EtherCAT", "PROFINET", "EtherNet/IP"),
        Article("can", "Giao thức CAN cho robot và thiết bị tự động hóa",
            Protocols, "Trung cấp", Bao, "10/06/2026", 6,
            "Tổng quan tín hiệu vi sai, cách phân xử bản tin và các cơ chế phát hiện lỗi trên bus CAN.",
            """
            Nhiều thiết bị có thể cùng sử dụng bus CAN. Khi hai nút bắt đầu truyền, cơ chế phân xử theo mã định danh cho bản tin có ưu tiên cao hơn tiếp tục truyền mà không phải hủy khung.

            Bài viết giải thích cấu trúc khung, phát hiện lỗi và cách cô lập nút lỗi để bus tiếp tục hoạt động. Tác giả liên hệ lựa chọn tốc độ bit, chiều dài đường dây và điện trở kết thúc với việc kết nối các bộ điều khiển và cảm biến trên AGV.
            """, Agv, "CAN", "Bus vi sai", "Tự động hóa"),
        Article("uart", "Giao thức UART trong điều khiển nhúng",
            Embedded, "Cơ bản", BaoAndTu, "01/06/2026", 5,
            "Giải thích truyền nối tiếp bất đồng bộ, cấu trúc khung UART và các thông số hai đầu cần thống nhất.",
            """
            UART trao đổi dữ liệu qua đường truyền và nhận mà không có đường xung đồng hồ riêng. Hai đầu thống nhất tốc độ baud, độ dài dữ liệu, kiểm tra chẵn lẻ và bit dừng để diễn giải từng khung.

            Tài liệu đối chiếu kiểm soát luồng phần cứng và phần mềm, ảnh hưởng của sai lệch baud và các giới hạn khi đường truyền dài. So sánh với I2C và SPI giúp chọn giao tiếp phù hợp cho từng kết nối trong robot.
            """, Agv, "UART", "Truyền thông nối tiếp", "Điều khiển nhúng"),
        Article("spi", "Giao thức SPI trong điều khiển nhúng",
            Embedded, "Cơ bản", BaoAndTu, "25/05/2026", 6,
            "Tìm hiểu cơ chế truyền đồng bộ SPI, chế độ xung nhịp và cách kết nối nhiều thiết bị ngoại vi.",
            """
            Bài viết mô tả các đường xung nhịp, dữ liệu hai chiều và tín hiệu chọn thiết bị. Cực tính và pha xung nhịp phải khớp giữa hai đầu để dữ liệu được lấy mẫu ở cạnh phù hợp.

            Khi có nhiều ngoại vi, bộ điều khiển thường dùng tín hiệu chọn riêng cho từng thiết bị. Báo cáo so sánh SPI với I2C và UART theo tốc độ, số chân cần dùng, khả năng định địa chỉ và khoảng cách kết nối.
            """, Agv, "SPI", "Bus đồng bộ", "Điều khiển nhúng"),
        Article("i2c", "Giao thức I2C trong điều khiển nhúng",
            Embedded, "Cơ bản", BaoAndTu, "22/05/2026", 5,
            "Khảo sát bus hai dây I2C, từ địa chỉ và tín hiệu bắt đầu đến xác nhận dữ liệu và giới hạn phần cứng.",
            """
            I2C dùng chung đường dữ liệu SDA và xung nhịp SCL. Bài viết mô tả cách thiết bị điều khiển chọn địa chỉ, thiết lập chiều truyền và kiểm tra tín hiệu xác nhận trên cùng bus.

            Tài liệu nêu cách điện trở kéo lên, điện dung dây và trùng địa chỉ ảnh hưởng đến độ ổn định. Đây là những yếu tố cần xem xét khi nhiều cảm biến cùng kết nối với vi điều khiển của robot.
            """, Agv, "I2C", "Cảm biến", "Điều khiển nhúng")
    ];

    private static KnowledgeArticle Article(
        string slug, string title, string category, string level, string author, string date,
        int readTime, string summary, string body, params string[] tags) => new()
    {
        Slug = $"lab-blog-{slug}",
        Title = title,
        Category = category,
        Level = level,
        Author = author,
        PublishedDate = date,
        ReadTimeMinutes = readTime,
        Summary = summary,
        ContentMarkdown = $"{body}\n\n[Đọc bản PDF](/lab/blog/{slug}.pdf)",
        Tags = ["Blog Tuần", .. tags],
        ReviewStatus = ArticleReviewStatus.Published
    };
}
