using web_robotics.Models;

namespace web_robotics.Services;

public static class LabProjectContent
{
    private const string AssetDirectory = "/lab/projects/";
    internal const string OiaPublicReportUrl = AssetDirectory + "platform-oia-cong-khai.docx";

    private static readonly Dictionary<string, string> OriginalDescriptions = GetProjects()
        .ToDictionary(project => project.Slug, project => project.DetailedDescription.ReplaceLineEndings("\n").Trim());

    public static bool HasOriginalDescription(ProjectItem project) =>
        OriginalDescriptions.TryGetValue(project.Slug, out var description) &&
        description == project.DetailedDescription.ReplaceLineEndings("\n").Trim();

    public static string? VisibleDescription(ProjectItem project) =>
        LabProjectDetails.GetSections(project.Slug).Count > 0 && HasOriginalDescription(project)
            ? null : project.DetailedDescription;

    public static string? VisibleImageContent(ProjectItem project) =>
        !string.IsNullOrWhiteSpace(project.ImageUrl) && project.AttachmentUrl == null
            ? project.ImageContent : null;

    public static List<ProjectItem> GetProjects() =>
    [
        new()
        {
            Title = "Robot AGV vận chuyển nội bộ",
            Slug = "lab-robot-agv",
            Category = "Autonomous Mobile Robot",
            Status = "Đang nghiên cứu",
            Year = 2026,
            ShortDescription = "Nguyên mẫu xe tự hành hai bánh chủ động phục vụ vận chuyển nội bộ. Nhóm đang tích hợp LiDAR, SLAM và Nav2 để xe lập bản đồ và tìm đường tới trạm.",
            DetailedDescription = """
                Khi tuyến trong kho thay đổi hoặc bị chắn tạm thời, xe cần nhận đích trên bản đồ và tìm lối vòng nếu còn đủ khoảng trống. Nguyên mẫu của Lab đã chạy điều khiển thủ công, di chuyển điểm–điểm và bám quỹ đạo tròn. Phần mềm giám sát hiển thị vị trí, quỹ đạo và vận tốc của xe.

                STM32 nhận số đếm encoder và điều khiển động cơ. Raspberry Pi 4 kết hợp thông tin bánh xe với hướng từ IMU bằng bộ lọc EKF. Dữ liệu LiDAR 2D phục vụ dựng bản đồ bằng SLAM và định vị trên bản đồ bằng AMCL. Nav2 dùng bản đồ để lập đường tới đích và cập nhật lối đi khi xuất hiện vật cản. Robot Gateway trao đổi lệnh và trạng thái với PLC hoặc Platform OIA.

                Báo cáo tháng 11/2026 ghi nhận SLAM và Nav2 đang được triển khai. Nhóm đề xuất kiểm chứng qua năm lượt chạy A–B với thùng carton chắn lối, không can thiệp thủ công và sai số dừng tối đa 10 cm. ArUco được chọn để tiếp tục thử bổ sung định vị tại trạm sau khi hệ dẫn đường ổn định.

                Thành viên cộng tác gồm Nguyễn Hải Long, Hà Tuấn Đạt và Phạm Hữu Phước.
                """,
            TechStack = "ROS 2 Humble, LiDAR SLAM, AMCL, Nav2, EKF, Modbus TCP, OPC UA, VDA 5050",
            Specifications = "Hai động cơ DC có encoder, Raspberry Pi 4, STM32, IMU 9 trục và LiDAR RPLIDAR C1. Giới hạn vận tốc thử trong nhà là 0,3 m/s.",
            LeadResearcher = "Hồ Dân Bảo",
            ImageUrl = AssetDirectory + "robot-agv.jpg",
            ImageCaption = "Nguyên mẫu Robot AGV trong báo cáo dự án.",
            KeyFeatures =
            [
                "Di chuyển thủ công, chạy điểm–điểm và bám quỹ đạo tròn trên nguyên mẫu.",
                "Theo dõi vị trí, vận tốc và quỹ đạo trên phần mềm giám sát.",
                "Kết hợp encoder và IMU để ước lượng chuyển động của xe.",
                "Robot Gateway trao đổi dữ liệu với PLC và Platform OIA."
            ]
        },
        new()
        {
            Title = "Platform OIA",
            Slug = "lab-platform-oia",
            Category = "Tích hợp hệ thống",
            Status = "Đang nghiên cứu",
            Year = 2026,
            ShortDescription = "Nền tảng kết nối dữ liệu từ AGV, PLC, camera AI và UAV qua MQTT để giám sát thiết bị và phối hợp trong các bài thử của Lab.",
            DetailedDescription = """
                Platform OIA (Open Integration Architecture) dùng các bộ chuyển đổi để đưa dữ liệu từ giao thức gốc của thiết bị về MQTT dưới dạng JSON. Giao diện giám sát, bản sao số hoặc luồng xử lý cảnh báo có thể đăng ký dữ liệu cần dùng tại broker. Bộ điều khiển trên xe vẫn quyết định chuyển động.

                Trong bản thử tại Lab, camera và máy chủ AI phát hiện người và xe. OIA dùng tọa độ để phát cảnh báo khoảng cách. Bộ điều khiển trên AGV đã dừng xe khi có người đến quá gần. Bản thử kết nối AGV và camera thật, cùng PLC và UAV mô phỏng.

                Nhóm dự kiến đo phản ứng dừng, kiểm tra việc kết nối với PLC và UAV thật, rồi mở rộng thử nghiệm với nhiều xe và camera. Giao diện giám sát có thể lấy dữ liệu từ kênh WSS chỉ đọc đã có trong bản thử.

                Thành viên cộng tác gồm Lê Vĩnh Khang, Đào Đình Bình, Mùi Hoàng Đông và Phạm Hữu Phước.
                """,
            TechStack = "Mosquitto, MQTT, JSON, Node-RED, VDA 5050, HTTPS, OPC UA, Modbus TCP, MAVLink",
            Specifications = "Bản thử chạy trên Raspberry Pi 4. Máy chủ AI gửi tọa độ qua HTTPS ở tần số 10 Hz trong bản demo.",
            LeadResearcher = "Hồ Dân Bảo",
            ImageUrl = AssetDirectory + "platform-oia.jpg",
            ImageCaption = "Bản đồ giám sát AGV và các đối tượng được phát hiện trong demo Platform OIA.",
            KeyFeatures =
            [
                "Tích hợp bốn nhóm thiết bị qua các bộ chuyển đổi giao thức.",
                "Phân quyền đọc và phát dữ liệu theo từng luồng MQTT.",
                "AGV thật dừng khi nhận cảnh báo người đến gần trong thử nghiệm.",
                "Cung cấp dữ liệu cho giao diện giám sát và bản sao số."
            ]
        },
        new()
        {
            Title = "Tái tạo kiến trúc 3D và trải nghiệm VR",
            Slug = "lab-tai-tao-3d-vr",
            Category = "Tái tạo 3D & VR",
            Status = "Đang nghiên cứu",
            Year = 2026,
            ShortDescription = "Tái tạo không gian kiến trúc tỷ lệ thực từ ảnh và video RGB, xuất bản vẽ CAD/BIM và cho phép đo đạc, bố trí nội thất trong phòng ảo.",
            DetailedDescription = """
                Nhóm thu dữ liệu RGB từ nhiều góc nhìn bằng robot gắn điện thoại và gimbal, có thể bổ sung ảnh cầm tay. Quy trình xử lý làm mờ khuôn mặt trước khi tái tạo. Nhóm chuẩn hóa tỷ lệ mô hình trong Blender và dùng phương pháp khớp mặt phẳng RANSAC để bổ sung phần tường hoặc sàn bị che khuất. Mô hình hỗ trợ xuất mặt bằng CAD (.dxf) và các cấu kiện BIM (.ifc).

                Mô hình được đưa vào Unity 6 để trải nghiệm trên kính PICO 4. Người dùng có thể di chuyển giữa các vị trí, đo khoảng cách giữa hai điểm và dùng cử chỉ tay để sắp xếp đồ vật.

                Báo cáo ghi nhận một chiều tường đo bằng máy laser là 6,000 m, còn trên mô hình là 6,012 m. Mức chênh 1,2 cm thuộc phép đo đó. Nhóm dự kiến tiếp tục kiểm chứng trên không gian nhiều phòng và công trình nhiều tầng.

                Nhóm thực hiện gồm Phạm Công Danh, Nguyễn Văn Tiến Dũng, Đặng Trọng An và Võ Lê Cao Kỳ. Hồ Dân Bảo kiểm duyệt báo cáo.
                """,
            TechStack = "RGB, Blender, RANSAC Planar Inpainting, DXF, IFC, Unity 6, PICO 4",
            Specifications = "Mô hình mục tiêu tỷ lệ 1:1. Bộ thước ảo hỗ trợ đo theo mét, centimet và milimet.",
            ImageUrl = AssetDirectory + "3d-vr.jpg",
            ImageCaption = "Mô hình phòng 3D với các nhãn kích thước từ báo cáo dự án.",
            KeyFeatures =
            [
                "Thu thập ảnh và video RGB bằng robot gắn điện thoại và gimbal.",
                "Tạo mô hình kiến trúc tỷ lệ thực và xuất dữ liệu CAD/BIM.",
                "Điều hướng và thao tác với nội thất bằng cử chỉ tay trong VR.",
                "Đo khoảng cách giữa hai điểm và xem kích thước vật thể."
            ]
        },
        new()
        {
            Title = "Filmbot – Xe tự hành quay phim",
            Slug = "lab-filmbot",
            Category = "Robot quay phim",
            Status = "Đang nghiên cứu",
            Year = 2026,
            ShortDescription = "Nguyên mẫu xe quay phim bốn bánh Mecanum. Chế độ Follow thử nghiệm phối hợp chuyển động xe và gimbal để giữ khoảng cách và bố cục theo chủ thể.",
            DetailedDescription = """
                Filmbot dùng một webcam để theo dõi người đã chọn và ước lượng khoảng cách dựa trên mô hình mặt sàn. Trong chế độ Follow, xe điều chỉnh khoảng cách tới chủ thể, còn gimbal xoay và nghiêng để giữ chủ thể tại vị trí đã chọn trong khung hình.

                Raspberry Pi 4 điều phối lệnh cho xe và gimbal. STM32 điều khiển bốn động cơ có encoder. Ứng dụng Windows và Android cho phép lái xe, điều khiển ghi hình và xem trước video qua Wi-Fi. Bản gốc lưu trên điện thoại quay và được chuyển khi người dùng yêu cầu.

                Chế độ Follow được thử ở mức nguyên mẫu với một diễn viên đi chậm trong khu vực có giám sát. Nhóm sẽ tiếp tục đo sai số giữ khoảng cách, độ lệch bố cục và phản ứng dừng khi mất dấu. Quay vòng quanh chủ thể, chạy song song và ghi hoặc phát lại đường máy là các hướng phát triển.

                Thành viên cộng tác gồm Phạm Hữu Phước, Mùi Hoàng Đông và Phạm Nguyễn Minh Trí.
                """,
            TechStack = "Raspberry Pi 4, STM32, Computer Vision, EKF, Bluetooth BLE, WebRTC",
            Specifications = "Bốn bánh Mecanum, bốn động cơ DC có encoder, webcam USB và điện thoại Android gắn trên gimbal DJI RS 3 Mini.",
            LeadResearcher = "Hồ Dân Bảo",
            ImageUrl = AssetDirectory + "filmbot.jpg",
            ImageCaption = "Nguyên mẫu xe tự hành quay phim và cụm gimbal trong báo cáo dự án.",
            KeyFeatures =
            [
                "Di chuyển tiến, lùi và ngang bằng đế xe bốn bánh Mecanum.",
                "Thử nghiệm chế độ Follow và chế độ bám chủ thể bằng gimbal khi xe đứng yên.",
                "Lái xe, xem hình trực tiếp và điều khiển ghi hình từ ứng dụng.",
                "Phân quyền người điều khiển và người quan sát trong ứng dụng."
            ]
        }
    ];

    public static IReadOnlyList<(string Title, string Url)> GetResources(string slug) => slug switch
    {
        "lab-robot-agv" =>
        [
            ("Tải báo cáo Robot AGV (.docx)", AssetDirectory + "robot-agv.docx"),
            ("Tải slide Robot AGV (.pptx)", AssetDirectory + "robot-agv.pptx")
        ],
        "lab-platform-oia" =>
        [
            ("Tải báo cáo Platform OIA – bản công khai (.docx)", OiaPublicReportUrl),
            ("Tải slide Platform OIA (.pptx)", AssetDirectory + "platform-oia.pptx")
        ],
        "lab-tai-tao-3d-vr" =>
        [
            ("Tải báo cáo tái tạo 3D và VR (.docx)", AssetDirectory + "3d-vr.docx"),
            ("Tải slide tái tạo 3D và VR (.pptx)", AssetDirectory + "3d-vr.pptx")
        ],
        "lab-filmbot" =>
        [
            ("Tải báo cáo Filmbot (.docx)", AssetDirectory + "filmbot.docx"),
            ("Tải slide Filmbot (.pptx)", AssetDirectory + "filmbot.pptx")
        ],
        _ => []
    };
}
