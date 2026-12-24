namespace web_robotics.Services;

public static partial class LabProjectDetails
{
    private const string OiaImages = "/lab/projects/oia/";
    private const string OiaSlides = "Slide báo cáo Platform OIA";
    private const string LabSlides = "Slide giới thiệu Lab Robotics và Tự động hóa";

    private static readonly LabProjectSection[] Oia =
    [
        new("oia-muc-tieu", "Bài toán và phạm vi thử nghiệm",
            [
                "Trong một kho hoặc xưởng, AGV biết vị trí và chế độ của xe, PLC theo dõi dây chuyền, còn camera AI phát hiện người. Mỗi hệ thống dùng giao thức riêng. Nếu nối trực tiếp từng cặp, số kết nối tăng nhanh và việc bổ sung một thiết bị có thể kéo theo thay đổi ở nhiều hệ thống.",
                "Platform OIA (Open Integration Architecture) đưa dữ liệu về một broker MQTT để các nhóm dùng chung trạng thái xe, dây chuyền và cảnh báo. Bản thử chạy trên Raspberry Pi 4 với Ubuntu 22.04, dùng AGV và camera thật cùng PLC và UAV mô phỏng. Phạm vi chính là giám sát. Yêu cầu tạm dừng trong bản thử là ngoại lệ, còn quyết định chuyển động được xử lý trên xe."
            ], []),
        new("oia-kien-truc", "Kiến trúc tích hợp và các bộ chuyển đổi",
            [
                "Mỗi bộ chuyển đổi giữ giao thức gốc ở phía thiết bị, chuẩn hóa dữ liệu thành JSON và đưa lên Mosquitto qua MQTT/TLS. Node-RED, dashboard hoặc bản sao số đăng ký các luồng cần dùng. Bản tin có thời điểm đo và trạng thái kết nối để bên nhận nhận biết dữ liệu đã cũ hoặc nguồn đã ngắt.",
                "Khi có thiết bị mới, nhóm dùng lại hoặc bổ sung một bộ chuyển đổi, khai báo luồng dữ liệu, cấp quyền theo vai trò và kiểm tra đầu cuối. Lớp cấu hình hiển thị mô tả nhãn tiếng Việt, đơn vị, kiểu hiển thị và ngưỡng cảnh báo. Một trường mới có thể xuất hiện trên giao diện thông qua cấu hình mà không phải viết lại cách lấy dữ liệu."
            ],
            [new(OiaImages + "kien-truc-mqtt.png", "Bốn nhóm thiết bị đưa dữ liệu qua bridge và broker MQTT để Node-RED, dashboard và bản sao số dùng chung.", OiaSlides + ", trang 6")],
            new("Bốn nhóm thiết bị và mức triển khai trong báo cáo", ["Thiết bị", "Giao thức", "Kết quả và phạm vi"],
                [
                    ["AGV", "VDA 5050 v2.x qua MQTT", "Kết nối xe thật, phát trạng thái, kết nối và mô tả khả năng. Một số trường như pin và eStop còn dùng giá trị tạm."],
                    ["PLC", "OPC UA hoặc Modbus TCP", "Đã đọc danh sách biến từ PLC ảo. Đường điều khiển PLC–AGV đi cục bộ. Thử PLC thật là bước tiếp theo."],
                    ["Camera và máy chủ AI", "HTTPS POST, 10 Hz", "Đã nhận tọa độ người và xe trong demo dùng camera thật của Lab AI."],
                    ["UAV", "MAVLink", "Đã nhận telemetry chỉ đọc từ ArduPilot SITL. Chưa thử bộ điều khiển bay thật."]
                ])),
        new("oia-canh-bao", "Từ nhận diện người tới yêu cầu dừng xe",
            [
                "Camera và máy chủ AI theo dõi người và AGV, gửi tọa độ về OIA. Node-RED tính khoảng cách và phát trạng thái SAFE, SLOW hoặc STOP. Nút giám sát trên AGV duy trì yêu cầu tạm dừng khi có cảnh báo STOP. Bộ điều khiển áp dụng yêu cầu ở tầng vận tốc cuối cùng, kể cả khi Nav2 đang dẫn đường.",
                "SAFE biểu thị khoảng cách trong vùng an toàn theo cấu hình. SLOW báo rằng người và xe đang ở gần nhau, còn báo cáo chưa định lượng mức giảm tốc. Khi cảnh báo quá hạn, thiết kế yêu cầu xe chuyển sang dừng. Nhóm tách xử lý này khỏi dashboard để vòng điều khiển trên xe tự xử lý khi dữ liệu đến muộn."
            ],
            [
                new(OiaImages + "luong-canh-bao.png", "Ba bước từ camera của Lab AI qua OIA tới bộ điều khiển vận tốc trên AGV.", OiaSlides + ", trang 9"),
                new(OiaImages + "nhan-dien-nguoi-va-xe.png", "Ảnh thử nghiệm theo dõi người và robot bằng camera, cạnh bản đồ tọa độ 2D.", LabSlides + ", trang 12")
            ]),
        new("oia-kiem-chung", "Demo trên AGV thật và kế hoạch kiểm chứng",
            [
                "Trong demo, AGV thật bám quỹ đạo đặt trước và PLC mô phỏng đóng vai trò giám sát. Khi một người đi vào vùng hoạt động, camera nhận diện người và xe. Báo cáo ghi nhận AGV đã dừng khi người tới quá gần.",
                "Kịch bản tiếp theo cần đo phản ứng dừng khi Nav2 dẫn xe từ A đến B vòng qua thùng carton. Nhóm cần thử tình huống người bước vào rồi rời khỏi vùng gần và tình huống ngắt dữ liệu máy chủ AI. Cần ghi thời điểm phát cảnh báo, thời điểm xe dừng và khoảng cách người–xe. Các giá trị độ trễ và ngưỡng khoảng cách vẫn cần xác nhận.",
                "Bộ tiêu chí còn yêu cầu kiểm tra bridge tự kết nối lại, báo mất kết nối đúng, ứng dụng giám sát chỉ đọc đúng luồng được phép và telemetry UAV có đúng đơn vị sau quy đổi."
            ],
            [
                new(OiaImages + "demo-dung-an-toan.jpg", "Khung hình từ video trình diễn tại Lab cho thấy AGV thật và người tham gia trên vùng thử.", LabSlides + ", trang 14"),
                new(OiaImages + "kich-ban-nav2.png", "Sơ đồ kiểm chứng được đề xuất với Nav2: đi từ A đến B, thử yêu cầu dừng và tình huống mất dữ liệu.", OiaSlides + ", trang 11")
            ]),
        new("oia-giam-sat", "Giám sát tập trung và vận hành nền tảng",
            [
                "Trên một giao diện, người vận hành có thể đối chiếu tọa độ và chế độ AGV, tag PLC, tọa độ do camera phát hiện cùng trạng thái kết nối của từng nguồn. OIA đã có kênh WSS chỉ đọc cho ứng dụng web. Một dashboard hoàn chỉnh để vận hành là hướng thí điểm được nêu trong slide.",
                "Broker dùng tài khoản riêng và giới hạn quyền theo vai trò cho từng bộ chuyển đổi, ứng dụng đọc dữ liệu và bộ phận giám sát an toàn. Báo cáo mô tả việc thử Mosquitto Dynamic Security trên broker kiểm thử, có bản sao cấu hình và kiểm tra lại từng kết nối trước khi áp dụng."
            ],
            [new(OiaImages + "demo-giam-sat-quy-dao.jpg", "Khung hình trình diễn giao diện theo dõi quỹ đạo AGV trên màn hình tại Lab.", LabSlides + ", trang 15")]),
        new("oia-gioi-han", "Giới hạn, hướng phát triển và nhóm thực hiện",
            [
                "Bản thử còn dùng PLC và UAV mô phỏng, một số trường trạng thái xe là giá trị tạm, và chưa xác nhận hiệu năng với nhiều camera hoặc nhiều xe. Các hướng thí điểm gồm đọc tag trên PLC dây chuyền, nhận telemetry từ UAV thật, thử phản ứng dừng với nhiều nguồn quan sát và chuẩn hóa dashboard vận hành.",
                "Bản sao số của kho là hướng dùng dữ liệu thời gian thực từ AGV, các trạm và cảnh báo kết hợp với không gian 3D. Báo cáo cũng ghi nhận hướng nghiên cứu Sparkplug B, kiểm thử chịu lỗi tự động và tìm hiểu CCSDS/DTN cho tích hợp trạm mặt đất ở giai đoạn sau.",
                "Hồ Dân Bảo phụ trách chính. Thành viên cộng tác gồm Lê Vĩnh Khang, Đào Đình Bình, Mùi Hoàng Đông và Phạm Hữu Phước. Nguồn đối chiếu gồm báo cáo ngày 25/11/2026, bộ slide Platform OIA và slide giới thiệu Lab."
            ], [])
    ];
}
