namespace web_robotics.Services;

public static partial class LabProjectDetails
{
    private static readonly LabProjectSection[] Vr =
    [
        new(
            "khao-sat-hien-trang",
            "Bài toán khảo sát hiện trạng",
            [
                "Khi cải tạo một căn phòng, người khảo sát phải đo tường, cửa và phần không gian còn trống quanh đồ nội thất. Góc khuất dễ bị bỏ sót, còn bản vẽ 2D khó giúp chủ nhà hình dung chiều cao hoặc độ rộng của lối đi. Nhóm nghiên cứu xây dựng quy trình dùng ảnh và video RGB để dựng lại phòng theo tỷ lệ thực, xuất bản vẽ và cho phép kiểm tra cách bố trí trong VR.",
                "Bản vẽ phục vụ kiến trúc sư và đơn vị thi công khi khảo sát, kiểm tra kích thước trước khi lắp đặt. Phòng ảo hỗ trợ người dùng thử vị trí bàn ghế hoặc xem không gian từ xa. Báo cáo ngày 25/11/2026 do Phạm Công Danh, Nguyễn Văn Tiến Dũng, Đặng Trọng An và Võ Lê Cao Kỳ thực hiện, với Hồ Dân Bảo kiểm duyệt."
            ],
            []),
        new(
            "thu-hinh-va-dung-3d",
            "Thu hình RGB và dựng mô hình 3D",
            [
                "Robot mang điện thoại trên gimbal để ghi hình từ nhiều góc. Khi khảo sát, nhóm ưu tiên đủ ánh sáng và giữ vùng chồng lấp giữa các góc quay để ghi được tường, sàn, cửa và nội thất. Ảnh cầm tay có thể bổ sung cho các vị trí khó quan sát.",
                "Phần mềm lọc khung hình mờ, phát hiện và làm mờ khuôn mặt trước khi dựng hình. Theo báo cáo, bước này chạy trên máy tính cá nhân tại chỗ. AI Vision hỗ trợ phân loại cấu kiện, còn Blender tinh chỉnh hình học và chuẩn hóa mô hình theo đơn vị mét để đưa sang các công cụ thiết kế và VR."
            ],
            [
                new("/lab/projects/3d-vr/robot-thu-hinh-rgb.png",
                    "Xe khảo sát mang điện thoại trên gimbal để ổn định góc quay khi thu thập ảnh và video RGB.",
                    "Báo cáo tái tạo 3D và VR, hình 2.2")
            ]),
        new(
            "ban-ve-cad-bim",
            "Mặt bằng CAD và mô hình BIM",
            [
                "Khi tủ hoặc bàn che khuất một phần tường và sàn, nhóm dùng RANSAC để khớp mặt phẳng trên phần bề mặt quan sát được rồi nội suy phần thiếu. Kết quả cung cấp hình học liên tục để tạo bản vẽ. Các phần được khôi phục theo mô hình mặt phẳng vẫn cần đối chiếu với hiện trạng nếu dùng để thi công.",
                "Luồng xuất dữ liệu tạo mặt bằng 2D dạng DXF và mô hình BIM dạng IFC, gồm các cấu kiện như tường, cửa đi và cửa sổ. Báo cáo mô tả việc gắn các chuỗi kích thước, chẳng hạn chiều dài tường, khoảng lọt lòng và chiều rộng cửa. Slide tổng quan cũng trình bày phương án xuất mô hình hình học dạng OBJ."
            ],
            []),
        new(
            "tuong-tac-va-do-vr",
            "Đi lại, thao tác và đo trong VR",
            [
                "Unity 6 đưa mô hình tỷ lệ 1:1 lên kính PICO 4. Người dùng đi bộ trong vùng theo dõi, di chuyển bằng cử chỉ hoặc dịch chuyển tức thời đến điểm chọn trên sàn. Cử chỉ chụm ngón cái và ngón trỏ dùng để chọn, nắm hoặc di chuyển vật thể. Nhóm mô tả cơ chế khóa bàn tay để giảm nhận diện nhầm và dùng thao tác chắp hai tay khi cần chuyển quyền điều khiển.",
                "Thước ảo tính khoảng cách giữa hai điểm A và B. Khi chọn đồ nội thất, hệ thống hiển thị khung bao và kích thước dài × rộng × cao. Menu hai tab cho phép đổi đơn vị giữa mét, centimét và milimét, xóa phép đo, chuyển sang danh sách phòng và vật thể hoặc khóa di chuyển trong lúc thao tác."
            ],
            [
                new("/lab/projects/3d-vr/theo-doi-ban-tay-pico.png",
                    "Minh họa các điểm theo dõi ngón tay và thao tác bằng tay khi đeo kính VR.",
                    "Báo cáo tái tạo 3D và VR, hình 2.1"),
                new("/lab/projects/3d-vr/menu-thuoc-do-vr.png",
                    "Tab thao tác trong VR cho phép chọn điểm đo, đổi đơn vị và xóa phép đo đang hiển thị.",
                    "Báo cáo tái tạo 3D và VR, hình 3.1")
            ]),
        new(
            "doi-chieu-may-do-laser",
            "Đối chiếu kích thước với máy đo laser",
            [
                "Nhóm thử nghiệm trên hai không gian đã có nội thất. Manor Study Room rộng 6,0 × 6,0 m, cao 3,0 m, có bàn làm việc, hai ghế và tủ tài liệu. Manor Lounge Room rộng 8,0 × 7,0 m, cao 3,2 m, có bàn trà, sofa và tủ trưng bày.",
                "Nhóm dùng số đo từ máy laser cầm tay làm đối chứng. Bảng dưới đây trình bày các số đo được báo cáo. Cột chênh lệch lấy giá trị trên mô hình trừ số đo laser, tính từ các số đã công bố. Đây là kết quả của đợt thử nghiệm nêu trong báo cáo."
            ],
            [
                new("/lab/projects/3d-vr/mo-hinh-manor-study-room.png",
                    "Mô hình Manor Study Room sau khi chuẩn hóa, có nhãn kích thước cho tường, sàn và nội thất.",
                    "Báo cáo tái tạo 3D và VR, hình 4.1")
            ],
            new LabProjectTable(
                "Kích thước mô hình và số đo tại hiện trường theo bảng 4.1 của báo cáo",
                ["Đối tượng đo", "Máy laser (m)", "Mô hình 3D (m)", "Chênh lệch (cm)"],
                [
                    ["Chiều dài tường", "6,000", "6,012", "+1,2"],
                    ["Chiều rộng phòng", "6,000", "5,988", "−1,2"],
                    ["Chiều cao trần", "3,000", "3,005", "+0,5"],
                    ["Bàn làm việc, dài × rộng", "1,400 × 0,800", "1,408 × 0,795", "+0,8 × −0,5"],
                    ["Chiều cao tủ tài liệu", "1,800", "1,810", "+1,0"],
                    ["Bề rộng thông thủy lối đi", "1,250", "1,242", "−0,8"]
                ])),
        new(
            "danh-gia-trai-nghiem",
            "Kết quả thử nghiệm trên kính VR",
            [
                "Báo cáo ghi nhận phòng ảo chạy ở 90 khung hình/giây trong cấu hình thử nghiệm. Trong nhóm 15 người, 100% thao tác được bằng cử chỉ sau 1–2 phút hướng dẫn và 93,3% đánh giá không gian trông chân thật.",
                "Báo cáo ghi nhận mức tiết kiệm thời gian trung bình 85% so với đo thủ công bằng thước dây. Nhóm đặt mục tiêu kiểm tra lại hiệu quả này qua nhiều ca khảo sát và tiếp tục đo độ phủ góc quay, chất lượng hình ảnh cũng như khả năng lặp lại kết quả."
            ],
            [
                new("/lab/projects/3d-vr/phong-ao-tren-unity.png",
                    "Nguyên mẫu phòng ảo trên Unity, với nội thất và bảng điều khiển dùng trong thử nghiệm.",
                    "Báo cáo tái tạo 3D và VR, hình 4.2")
            ]),
        new(
            "huong-phat-trien-vr",
            "Mở rộng khảo sát và ứng dụng",
            [
                "Nhóm dự kiến mở rộng thử nghiệm sang công trình nhiều phòng và nhiều tầng, bổ sung chế độ để kiến trúc sư và chủ nhà cùng tham gia qua mạng và mô phỏng ánh sáng mặt trời theo thời điểm trong ngày. Khảo sát bất động sản từ xa, thử bố trí nội thất và số hóa di tích là các hướng ứng dụng được nêu trong báo cáo.",
                "Một hướng phối hợp với dự án Filmbot là cho xe ghi hình địa điểm, dùng ảnh có vùng chồng lấp để dựng lại bối cảnh rồi thử vị trí và đường máy trên kính VR. Ê-kíp có thể kiểm tra trước đoạn nào chủ thể bị che khuất và quay thử tại địa điểm để đối chiếu bố cục."
            ],
            [
                new("/lab/projects/3d-vr/xe-khao-sat-boi-canh.jpeg",
                    "Góc nhìn khác của xe mang điện thoại và gimbal, minh họa bước thu hình địa điểm trong quy trình khảo sát bối cảnh.",
                    "Slide giới thiệu Lab Robotics và Tự động hóa, trang 26")
            ])
    ];
}
