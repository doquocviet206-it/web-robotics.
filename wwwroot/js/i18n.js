(() => {
    const langKey = 'robolab-lang';
    const root = document.documentElement;

    const viToEn = new Map([
        // Navigation & Layout
        ['Trang chủ', 'Home'],
        ['Về đầu trang', 'Back to top'],
        ['Dự án', 'Projects'],
        ['Dự án chờ duyệt', 'Projects awaiting review'],
        ['Chế độ biên tập', 'Editor view'],
        ['Soạn thảo', 'Edit form'],
        ['Duyệt bản xem trước', 'Review preview'],
        ['Xem trước dự án', 'Project preview'],
        ['Xem trước bài viết', 'Article preview'],
        ['Chọn tiêu đề, tóm tắt hoặc đoạn văn để sửa trực tiếp.', 'Select the title, summary or a paragraph to edit it.'],
        ['Nhập tiêu đề', 'Enter a title'],
        ['Nhập tóm tắt', 'Enter a summary'],
        ['Nội dung', 'Content'],
        ['Nhập nội dung…', 'Enter content…'],
        ['Chú thích ảnh', 'Image caption'],
        ['↑ Lên', '↑ Up'],
        ['↓ Xuống', '↓ Down'],
        ['Đưa ảnh lên', 'Move image up'],
        ['Đưa ảnh xuống', 'Move image down'],
        ['Gỡ ảnh', 'Remove image'],
        ['Xóa ảnh khỏi bài', 'Remove image from post'],
        ['← Quản lý dự án', '← Manage projects'],
        ['Danh sách bản nháp', 'Project drafts'],
        ['Chưa có bản nháp chờ duyệt', 'No drafts awaiting review'],
        ['Bản nháp sẽ xuất hiện ở đây sau khi lưu dự án.', 'Saved project drafts will appear here.'],
        ['Phiên bản', 'Version'],
        ['Bản sửa của dự án đã đăng', 'Revision of a published project'],
        ['Dự án mới', 'New project'],
        ['Xem và chỉnh sửa', 'Review and edit'],
        ['Lưu bản nháp', 'Save draft'],
        ['Duyệt và xuất bản', 'Approve and publish'],
        ['Đang duyệt bản nháp. Chỉnh sửa trong biểu mẫu hoặc bảng xem trước.', 'Review this draft in the form or edit it in the preview.'],
        ['Lưu bản nháp để xem lại và duyệt trước khi xuất bản.', 'Save a draft to review and approve before publishing.'],
        ['Xem, thêm, sửa, duyệt xuất bản và xóa', 'View, create, edit, approve publication and delete'],
        ['Tất cả dự án', 'All Projects'],
        ['Sản phẩm đã hoàn thành', 'Completed Products'],
        ['Robot tự hành (AMR)', 'Autonomous Mobile Robot (AMR)'],
        ['Cánh tay Robot (7-DoF)', 'Robotic Arm (7-DoF)'],
        ['Robot bốn chân & Hình người', 'Quadruped & Humanoid'],
        ['Kiến thức', 'Knowledge'],
        ['Nghiên cứu', 'Research'],
        ['Tài liệu', 'Documents'],
        ['PHÒNG THÍ NGHIỆM', 'RESEARCH LAB'],
        ['Tra cứu kiến thức, robot...', 'Search knowledge, robots...'],
        ['Tìm kiếm', 'Search'],
        ['Tìm kiếm nội dung', 'Search content'],
        ['Đến nội dung chính', 'Skip to main content'],
        ['Mở menu điều hướng', 'Toggle navigation'],
        ['Đổi giao diện Sáng / Tối', 'Toggle Light / Dark theme'],
        ['Đổi giao diện Sáng hoặc Tối', 'Toggle Light or Dark theme'],
        ['Chuyển ngôn ngữ Việt / Anh', 'Switch language VI / EN'],

        // Home Page
        ["Phòng thí nghiệm RoboLab","RoboLab Research Laboratory"],
        ["Robotics & trí tuệ nhân tạo","Robotics & Artificial Intelligence"],
        ["Khám phá robot tự hành, cánh tay máy và thị giác máy tính qua các dự án của phòng thí nghiệm.","Explore autonomous robots, robotic arms and computer vision through our lab projects."],
        ["Kiến thức robot","Robotics Knowledge"],
        ["Khám phá RoboLab","Explore RoboLab"],
        ["Dự án trước","Previous project"],
        ["Dự án tiếp theo","Next project"],
        ["Robot hình người với lớp vỏ bạc và các khớp cơ khí","Humanoid robot with silver panels and mechanical joints"],
        ["Sản phẩm","Products"],
        ["Bài báo","Papers"],
        ["Phòng Thí Nghiệm Nghiên Cứu Robotics & Trí Tuệ Nhân Tạo","Robotics and Artificial Intelligence Research Laboratory"],
        ["Phòng Thí Nghiệm Robotics & Trí Tuệ Nhân Tạo (RoboLab)","Robotics and Artificial Intelligence Laboratory (RoboLab)"],
        ["AeroBot-AMR 500: Robot Tự Hành Vận Chuyển Hàng Nặng Trong Kho Thông Minh","AeroBot-AMR 500: Heavy-Payload Mobile Robot for Smart Warehouses"],
        ["CyberArm 7-DoF: Cánh Tay Robot Công Nghiệp Tinh Xảo Hỗ Trợ AI Vision","CyberArm 7-DoF: Precision Industrial Robot Arm with AI Vision"],
        ["Quadro-Titan: Robot Bốn Chân Vượt Địa Hình Cứu Hộ & Tuần Tra","Quadro-Titan: All-Terrain Quadruped for Rescue and Patrol"],
        ["MediBot-Delivery: Robot Khử Khuẩn Và Phục Vụ Y Tế Nội Viện","MediBot-Delivery: Hospital Disinfection and Service Robot"],
        ["NexusHumanoid: Hệ Thống Thân Robot Hình Người Bán Tự Hành","NexusHumanoid: Semi-Autonomous Humanoid Torso"],
        ["AgriScan-Drone: Máy Bay Không Người Lái Phân Tích Cây Trồng Bằng AI","AgriScan-Drone: AI-Powered Crop Monitoring Drone"],
        ["Robot tự hành công nghiệp tải trọng 500kg, tích hợp LiDAR 360°, camera 3D Depth, thuật toán SLAM thời gian thực và bàn nâng thủy lực tự động kết nối ERP/WMS.","An industrial mobile robot with a 500 kg payload, 360° LiDAR, a 3D depth camera, real-time SLAM and an automated hydraulic lift integrated with ERP and warehouse management systems."],
        ["Cánh tay robot 7 bậc tự do sử dụng động cơ không chổi than tích hợp hộp số sóng Harmonic Drive, trang bị cảm biến lực 6 trục ở cổ tay và camera RGB-D trên đầu gắp.","A seven-axis robotic arm with brushless motors, harmonic drives, a six-axis wrist force sensor and a gripper-mounted RGB-D camera."],
        ["Robot bốn chân phỏng sinh học có khả năng vượt bậc thang, dốc đứng, sỏi đá gập ghềnh và bùn lầy, phục vụ kiểm tra nhà máy điện hạt nhân và cứu hộ thiên tai.","A bio-inspired quadruped that traverses stairs, steep slopes, loose rock and mud for nuclear plant inspections and disaster response."],
        ["Robot dịch vụ y tế trang bị hệ thống đèn khử khuẩn UV-C công suất cao kết hợp buồng chứa thuốc có mã khóa điện tử, tích hợp gọi thang máy tự động.","A hospital service robot with high-power UV-C disinfection lamps, an electronically locked medicine compartment and automatic elevator calling."],
        ["Mô hình robot hình người tỷ lệ 1:1 thử nghiệm khả năng phối hợp thị giác - ngôn ngữ - hành động (VLA Models) và thao tác hai tay khéo léo (Bimanual Manipulation).","A life-size humanoid platform for testing vision-language-action models and dexterous two-handed manipulation."],
        ["Hệ thống máy bay không người lái tự hành quét đa phổ, tự động phát hiện sâu bệnh, phân tích chỉ số NDVI và phun thuốc mục tiêu chính xác từng centimet.","An autonomous multispectral drone that detects crop pests and disease, analyzes NDVI and applies targeted sprays with centimeter-level precision."],
        ["Tổng quan kiến trúc ROS 2 (Robot Operating System) từ cơ bản đến nâng cao","ROS 2 Architecture: From Fundamentals to Advanced Concepts"],
        ["Toàn diện về SLAM (Simultaneous Localization and Mapping) cho Robot Tự Hành","SLAM for Autonomous Robots"],
        ["Động học Robot Manipulator: Ma trận Denavit-Hartenberg (DH) và Bài toán Động học Nghịch (IK)","Robot Arm Kinematics: Denavit–Hartenberg Matrices and Inverse Kinematics"],
        ["Ứng dụng Thị giác máy tính 3D và Deep Learning trong Robot gắp phân loại (Bin-Picking)","3D Computer Vision and Deep Learning for Robotic Bin Picking"],
        ["Kỹ thuật Thiết kế Động cơ Không Chổi Than (BLDC) & Bộ điều khiển FOC cho Robot Chân và Khớp Tay","Brushless Motor Design and Field-Oriented Control for Robot Legs and Arms"],
        ["Khung chuẩn an toàn công nghiệp ISO 3691-4 và ISO 10218 cho Robot Tự hành & Cobot","ISO 3691-4 and ISO 10218 Safety Standards for Mobile and Collaborative Robots"],
        ["Khám phá kiến trúc nền tảng ROS 2 dựa trên chuẩn DDS, so sánh chi tiết với ROS 1, cách thức hoạt động của Node, Topic, Service, Action và cơ chế Real-Time Executor.","Explore the DDS-based architecture of ROS 2, how it differs from ROS 1, and how nodes, topics, services, actions and real-time executors work."],
        ["Phân tích nguyên lý toán học đằng sau bài toán vừa định vị vừa lập bản đồ (SLAM): Phân loại LiDAR SLAM vs Visual SLAM, Kalman Filter, Graph-based SLAM và đóng vòng lặp (Loop Closure).","Explore the mathematics of simultaneous localization and mapping, including LiDAR and visual SLAM, Kalman filtering, graph-based methods and loop closure."],
        ["Hướng dẫn chi tiết từng bước đặt hệ tọa độ theo chuẩn Denavit-Hartenberg (DH Parameters), tính toán động học thuận (Forward Kinematics) và giải phương trình động học nghịch (IK) bằng giải tích lẫn số học.","Assign coordinate frames using Denavit–Hartenberg parameters, calculate forward kinematics and solve inverse kinematics analytically and numerically."],
        ["Cách tích hợp camera đám mây điểm RGB-D với mô hình mạng nơ-ron nhận dạng vật thể và ước lượng điểm gắp an toàn 6-DoF chống va chạm trong thùng hàng công nghiệp.","Combine RGB-D point clouds with neural networks to identify parts in industrial bins and estimate collision-free six-degree-of-freedom grasps."],
        ["Nguyên lý điều khiển tựa từ thông (Field Oriented Control - FOC), thuật toán biến đổi Clarke-Park, giải pháp đọc encoder tuyệt đối SSI/BiSS-C và mạch công suất MOSFET cho robot di động.","Explore field-oriented control, Clarke and Park transforms, SSI/BiSS-C absolute encoders and MOSFET power stages for mobile robots."],
        ["Tổng hợp các quy chuẩn an toàn bắt buộc khi thiết kế, lập trình và chuyển giao robot tự hành (AGV/AMR) và robot cộng tác (Cobot) làm việc chung không gian với người lao động.","Review safety requirements for designing, programming and commissioning AGVs, AMRs and collaborative robots that share space with workers."],
        ['ROBOTICS · TRÍ TUỆ NHÂN TẠO · KỸ THUẬT', 'ROBOTICS · AI · ENGINEERING'],
        ['Từ ý tưởng đến', 'From idea to'],
        ['robot của tương lai.', 'robots of the future.'],
        ['Nghiên cứu chế tạo các hệ thống Robot tự hành (AMR), cánh tay robot thao tác chính xác cao, robot phỏng sinh học và thị giác máy tính 3D. Cung cấp nền tảng tri thức mở, tài liệu kỹ thuật chuẩn mực cho cộng đồng khoa học và doanh nghiệp.', 'Researching and building Autonomous Mobile Robots (AMR), high-precision robotic arms, bio-inspired robots, and 3D computer vision. Providing an open knowledge base and technical standards for researchers and industry.'],
        ['Khám phá dự án', 'Explore Projects'],
        ['Đọc kiến thức Robot', 'Read Robotics Knowledge'],
        ['Tìm ROS 2, SLAM, AeroBot...', 'Search ROS 2, SLAM, AeroBot...'],
        ['Tìm kiếm kiến thức và dự án', 'Search knowledge and projects'],
        ['Dự án Robot R&D', 'R&D Robot Projects'],
        ['Sản phẩm Hoàn thiện', 'Completed Products'],
        ['Bài báo IEEE / Q1', 'IEEE / Q1 Papers'],
        ['Sản phẩm tiêu biểu', 'Featured Product'],
        ['Dự án R&D', 'R&D Project'],
        ['Đã hoàn thành', 'Completed'],
        ['Đang nghiên cứu', 'In Research'],
        ['Hệ Thống Nghiên Cứu', 'Research Systems'],
        ['Dự Án Robot Tiêu Biểu', 'Featured Robotics Projects'],
        ['Các mô hình thử nghiệm và thành tựu chế tạo tại phòng thí nghiệm', 'Experimental prototypes and fabrication achievements at the lab'],
        ['Xem tất cả dự án', 'View All Projects'],
        ['Chi tiết', 'Details'],
        ['Công nghệ:', 'Tech:'],
        ['Nền Tảng Kiến Thức Chuyên Sâu', 'In-Depth Knowledge Base'],
        ['Cơ Sở Tri Thức Kỹ Thuật Robot', 'Robotics Engineering Knowledge Base'],
        ['Tài liệu, giáo trình mở và bài giảng kỹ thuật do các chuyên gia biên soạn', 'Open curriculum, guides, and technical lectures authored by experts'],
        ['Vào kho kiến thức', 'Open Knowledge Base'],
        ['Đọc tóm tắt →', 'Read summary →'],
        ['Thành Tựu Học Thuật', 'Academic Achievements'],
        ['Công Bố Khoa Học Quốc Tế', 'International Scientific Publications'],
        ['Các công trình xuất bản tại IEEE Transactions, ICRA, IROS', 'Works published in IEEE Transactions, ICRA, and IROS'],
        ['Xem tất cả công bố', 'View All Publications'],
        ['Xem trên IEEE', 'View on IEEE'],
        ['Về Phòng Thí Nghiệm', 'About the Lab'],
        ['Hướng Nghiên Cứu & Cơ Sở Vật Chất RoboLab', 'RoboLab Research Directions & Facilities'],
        ['Thành lập từ năm 2015, kết hợp điều khiển tự động kinh điển, cơ khí chính xác và trí tuệ nhân tạo.', 'Founded in 2015, combining classical automatic control, precision mechanics, and artificial intelligence.'],
        ['Tài liệu & Quy chuẩn Lab (SOP)', 'Lab Docs & Safety SOP'],
        ['Robot Tự Hành (AMR)', 'Autonomous Mobile Robots (AMR)'],
        ['Xe tự hành kho xưởng, Cartographer LiDAR SLAM, điều hướng Nav2 và điều phối đội xe.', 'Warehouse AMRs, Cartographer LiDAR SLAM, Nav2 navigation, and fleet orchestration.'],
        ['Cánh Tay Robot 7-DoF', '7-DoF Robotic Arms'],
        ['Điều khiển lực đàn hồi (Impedance Control), kẹp mềm phỏng sinh học và thao tác chính xác.', 'Impedance control, bio-inspired soft grippers, and high-precision manipulation.'],
        ['Thị Giác 3D & AI', '3D Vision & AI'],
        ['Xử lý đám mây điểm 3D, ước lượng tư thế 6-DoF và nhận diện gắp vật thể lộn xộn.', '3D point cloud processing, 6-DoF pose estimation, and cluttered bin-picking.'],
        ['Điều Khiển FOC & RTOS', 'FOC Control & RTOS'],
        ['Thiết kế mạch điều khiển BLDC FOC, bus thời gian thực EtherCAT/CAN-FD và Xenomai.', 'BLDC FOC driver hardware, real-time EtherCAT/CAN-FD bus, and Xenomai RTOS.'],
        ['Xưởng Chế Tác Vi Mạch & SMT', 'PCB & SMT Fabrication Lab'],
        ['Trang bị dây chuyền dán linh kiện SMT tự động, lò hàn đối lưu 8 vùng nhiệt và máy hiện sóng 500MHz.', 'Equipped with automated SMT pick-and-place, 8-zone reflow oven, and 500MHz oscilloscopes.'],
        ['Cụm Máy Chủ GPU AI', 'AI GPU Compute Cluster'],
        ['Hệ thống máy chủ NVIDIA HGX chuyên dụng cho mô phỏng Sim-to-Real (Isaac Gym, MuJoCo) và huấn luyện VLA.', 'NVIDIA HGX servers dedicated to Sim-to-Real simulation (Isaac Gym, MuJoCo) and VLA training.'],
        ['Khu Thử Nghiệm Thực Địa 500m²', '500m² Field Testing Arena'],
        ['Mô hình kho thông minh chuẩn công nghiệp, sàn dốc, cầu thang giả lập và khu thử nghiệm robot y tế.', 'Industrial smart-warehouse mockups, ramps, stairs, and medical robotics test zones.'],

        // Footer & Chatbot
        ['Phòng Thí Nghiệm Nghiên Cứu & Phát Triển Robotics Tiên Tiến. Tiên phong phát triển các hệ thống Robot tự hành (AMR), cánh tay thao tác thông minh, robot phỏng sinh học và ứng dụng AI Vision trong công nghiệp hiện đại.', 'Advanced Robotics & AI Research Laboratory. Pioneering Autonomous Mobile Robots (AMR), intelligent manipulators, bio-inspired robotics, and industrial AI Vision.'],
        ['Dự Án & Sản Phẩm', 'Projects & Products'],
        ['Sản phẩm hoàn thành', 'Completed Products'],
        ['Kiến Thức & Nghiên Cứu', 'Knowledge & Research'],
        ['Kiến trúc ROS 2', 'ROS 2 Architecture'],
        ['Thuật toán SLAM', 'SLAM Algorithms'],
        ['Động học & Inverse Kinematics', 'Kinematics & Inverse Kinematics'],
        ['Công bố IEEE / ISI', 'IEEE / ISI Publications'],
        ['Thông Tin Liên Hệ', 'Contact Information'],
        ['Tòa nhà Công nghệ cao R&D, Khu Đô thị Đại học, TP. Hà Nội / TP. Hồ Chí Minh', 'High-Tech R&D Building, University Campus, Hanoi / Ho Chi Minh City'],
        ['Thứ Hai - Thứ Bảy: 08:00 - 18:00', 'Mon - Sat: 08:00 - 18:00'],
        ['© 2026 Phòng Thí Nghiệm Robotics & Trí Tuệ Nhân Tạo (RoboLab).', '© 2026 Advanced Robotics & AI Research Laboratory (RoboLab).'],
        ['Tài liệu & Quy chuẩn (SOP)', 'Docs & Safety SOP'],
        ['Hợp tác Doanh nghiệp', 'Industry Partnership'],
        ['Quản trị', 'Admin'],
        ['Đăng xuất', 'Sign out'],
        ['Trợ Lý Thông Minh RoboLab', 'RoboLab AI Assistant'],
        ['Hỏi về ROS 2, SLAM, FOC & dự án', 'Ask about ROS 2, SLAM, FOC & projects'],
        ['Xin chào! Tôi là Trợ lý AI của Robotics Lab.', 'Hello! I am the Robotics Lab AI Assistant.'],
        ['Tôi có thể giải đáp nhanh mọi thắc mắc của bạn về lý thuyết Robot (ROS 2, SLAM, FOC, Động học Inverse Kinematics), thông số các sản phẩm của Lab hoặc hướng dẫn tải tài liệu.', 'I can quickly answer your questions on robotics theory (ROS 2, SLAM, FOC, Inverse Kinematics), lab product specs, and technical documents.'],
        ['Câu hỏi gợi ý:', 'Suggested questions:'],
        ['Nguyên lý SLAM', 'SLAM Principles'],
        ['Kỹ thuật FOC', 'FOC Technique'],
        ['Nhập câu hỏi kỹ thuật hoặc tra cứu thông tin lab...', 'Enter a technical question or search lab info...'],
        ['Gửi', 'Send'],
        ['Hỏi Trợ lý AI Robotics', 'Ask Robotics AI Assistant'],

        // Projects & Project Detail
        ['Dự án Robot', 'Robotics Projects'],
        ['Danh Mục Nghiên Cứu & Phát Triển', 'R&D Portfolio'],
        ['Các Dự Án Robot Của Phòng Thí Nghiệm', 'Laboratory Robotics Projects'],
        ['Tổng hợp các mẫu robot tự hành, cánh tay thao tác, robot phỏng sinh học và drone', 'Collection of autonomous mobile robots, manipulators, bio-inspired robots, and drones'],
        ['Tìm theo tên robot, công nghệ...', 'Search by robot name, tech...'],
        ['-- Tất cả lĩnh vực --', '-- All categories --'],
        ['Xe tự hành (AMR)', 'Autonomous Mobile Robot (AMR)'],
        ['Cánh tay Robot', 'Robotic Arm'],
        ['Robot Bốn Chân', 'Quadruped Robot'],
        ['Robot Hình Người', 'Humanoid Robot'],
        ['Drone & UAV Nông Nghiệp', 'Agricultural Drone & UAV'],
        ['Robot Y Tế', 'Medical Robot'],
        ['-- Tất cả trạng thái --', '-- All statuses --'],
        ['Lọc kết quả', 'Filter'],
        ['Xóa bộ lọc', 'Clear filters'],
        ['Chuẩn công nghiệp', 'Industrial Grade'],
        ['Nguyên mẫu R&D', 'R&D Prototype'],
        ['Sản Phẩm Sẵn Sàng Chuyển Giao', 'Production-Ready Products'],
        ['Sản Phẩm Robot Đã Hoàn Thành', 'Completed Robotics Products'],
        ['Sản phẩm hoàn thiện', 'Completed Product'],
        ['Thông số kỹ thuật then chốt:', 'Key Specifications:'],
        ['TÍNH NĂNG ĐẶC BIỆT:', 'KEY FEATURES:'],
        ['Xem chi tiết sản phẩm', 'View Product Details'],
        ['Liên hệ chuyển giao', 'Contact for Transfer'],
        ['Tóm tắt tổng quan:', 'Executive Summary:'],
        ['Mô Tả Kỹ Thuật Chi Tiết', 'Detailed Technical Description'],
        ['Tính Năng & Đột Phá Kỹ Thuật', 'Features & Technical Breakthroughs'],
        ['Bạn muốn tìm hiểu sâu về kỹ thuật của robot này?', 'Want to explore the engineering behind this robot?'],
        ['Hỏi trực tiếp Trợ lý AI của Lab về giải thuật điều khiển, sơ đồ mạch hoặc cách cài đặt ROS 2.', 'Ask the Lab AI Assistant about control algorithms, schematics, or ROS 2 setup.'],
        ['Tra cứu với AI', 'Ask AI Assistant'],
        ['Thông Số Kỹ Thuật', 'Technical Specifications'],
        ['Phân khúc / Lĩnh vực:', 'Category / Domain:'],
        ['Trạng thái:', 'Status:'],
        ['Công nghệ / Tech Stack:', 'Tech Stack:'],
        ['Chủ nhiệm đề tài:', 'Lead Researcher:'],
        ['Cấu hình phần cứng:', 'Hardware Configuration:'],
        ['Tài liệu tích hợp (SDK/API)', 'Integration Docs (SDK/API)'],
        ['Dự Án Liên Quan', 'Related Projects'],
        ['Chưa có thông tin', 'Not specified'],

        // Knowledge & Knowledge Detail
        ['Kiến thức Robot', 'Robotics Knowledge'],
        ['Kho Tri Thức Robotics', 'Robotics Knowledge Hub'],
        ['Cơ Sở Tri Thức Kỹ Thuật Robot Mở', 'Open Robotics Engineering Knowledge Base'],
        ['Hỗ trợ tra cứu lý thuyết điều khiển, ROS 2, thuật toán SLAM, Động học Robot, Thị giác máy tính và Phần cứng FOC', 'Explore control theory, ROS 2, SLAM algorithms, robot kinematics, computer vision, and FOC hardware'],
        ['Hỏi AI Kiến Thức Nhanh', 'Ask AI Assistant'],
        ['Tất cả', 'All'],
        ['-- Tất cả cấp độ --', '-- All levels --'],
        ['Cơ bản', 'Beginner'],
        ['Trung cấp', 'Intermediate'],
        ['Nâng cao', 'Advanced'],
        ['Chuyên sâu', 'Expert'],
        ['Tra cứu bài viết', 'Search Articles'],
        ['Tóm lược kiến thức cốt lõi:', 'Core Knowledge Summary:'],
        ['Từ khóa liên quan:', 'Related tags:'],
        ['Chưa hiểu rõ một phương trình hoặc thuật toán?', 'Need help with an equation or algorithm?'],
        ['Hỏi ngay Trợ lý AI để giải thích chi tiết từng bước bằng ngôn ngữ trực quan.', 'Ask the AI Assistant for a clear step-by-step explanation.'],
        ['Hỏi AI ngay', 'Ask AI Now'],
        ['Bài Viết Liên Quan', 'Related Articles'],
        ['Tài Liệu Kèm Theo', 'Attached Resources'],
        ['Tải bộ mã nguồn mẫu (C++ / Python) và file cấu hình URDF / Launch file liên quan đến bài viết này.', 'Download sample source code (C++ / Python) and URDF / Launch files for this article.'],
        ['Xem trung tâm tài liệu Lab', 'Open Lab Document Center'],

        // Research & Docs & Search & Contact
        ['Công Bố Khoa Học Quốc Tế', 'International Scientific Publications'],
        ['Kết Quả Nghiên Cứu & Công Bố Khoa Học', 'Research Output & Scientific Publications'],
        ['100% Thẩm định quốc tế', '100% Peer-Reviewed'],
        ['-- Tất cả lĩnh vực nghiên cứu --', '-- All research areas --'],
        ['-- Tất cả năm xuất bản --', '-- All years --'],
        ['Lọc công bố', 'Filter Publications'],
        ['Tài Liệu Kỹ Thuật & Quy Chuẩn SOP', 'Technical Docs & SOP'],
        ['Tài Liệu Hướng Dẫn Kỹ Thuật & Dữ Liệu Mở', 'Technical Guides & Open Datasets'],
        ['Xem Quy Chuẩn An Toàn Lab (SOP)', 'View Lab Safety SOP'],
        ['Tất cả tài liệu', 'All Documents'],
        ['Quy chuẩn An toàn (SOP)', 'Safety SOP'],
        ['Hướng dẫn cài đặt', 'Setup Guides'],
        ['Sơ đồ phần cứng', 'Hardware Schematics'],
        ['Dữ liệu mở', 'Open Datasets'],
        ['Tài liệu API & SDK', 'API & SDK Docs'],
        ['Đối tượng áp dụng:', 'Target audience:'],
        ['Kích thước file / Định dạng:', 'File size / Format:'],
        ['Đã phê duyệt 2026', 'Approved 2026'],
        ['Tải về', 'Download'],
        ['Xem tóm tắt', 'View Summary'],
        ['Tra Cứu Toàn Diện', 'Omni-Search'],
        ['Tra Cứu Thông Tin & Kiến Thức Robot', 'Search Robotics Info & Knowledge'],
        ['Tìm kiếm xuyên suốt các dự án, bài viết kỹ thuật, bài báo quốc tế và tài liệu SOP', 'Search across projects, technical articles, international papers, and SOP documents'],
        ['Tra Cứu', 'Search'],
        ['Bộ lọc hiển thị:', 'Filter results:'],
        ['Nhập từ khóa để bắt đầu tra cứu', 'Enter a keyword to start searching'],
        ['Liên hệ & Hợp tác', 'Contact & Partnership'],
        ['Hợp Tác Công Nghệ', 'Technology Partnership'],
        ['Chuyển Giao Công Nghệ & Tiếp Nhận Nghiên Cứu', 'Technology Transfer & Research Collaboration'],
        ['Địa Chỉ Phòng Thí Nghiệm', 'Laboratory Address'],
        ['Tuyển Sinh & Học Bổng NCS', 'Admissions & PhD Fellowships'],
        ['Gửi Yêu Cầu Hợp Tác', 'Send Collaboration Request'],
        ['Họ và tên *', 'Full name *'],
        ['Đơn vị / Doanh nghiệp', 'Organization / Company'],
        ['Email liên hệ *', 'Contact Email *'],
        ['Số điện thoại', 'Phone number'],
        ['Mục đích hợp tác', 'Collaboration purpose'],

        // Admin Panel
        ['Quản trị nội dung', 'Content Admin'],
        ['Bài viết', 'Articles'],
        ['Công bố', 'Publications'],
        ['Tài khoản', 'Accounts'],
        ['Giao diện web', 'Site Theme'],
        ['Đổi mật khẩu', 'Change Password'],
        ['Xem trang chủ', 'View Public Site'],
        ['Quản trị / Nội dung', 'Admin / Content'],
        ['Quản trị / Toàn trang', 'Admin / Site-wide'],
        ['← Về danh sách', '← Back to list'],
        ['← Quản lý nội dung', '← Content Management'],
        ['Tìm kiếm', 'Search'],
        ['Nhập từ khóa', 'Enter keyword'],
        ['Danh mục', 'Category'],
        ['Tất cả danh mục', 'All categories'],
        ['Áp dụng', 'Apply'],
        ['Bỏ lọc', 'Reset'],
        ['Tiêu đề', 'Title'],
        ['Trạng thái', 'Status'],
        ['Cấp độ', 'Level'],
        ['Tác giả', 'Author'],
        ['Phiên bản', 'Version'],
        ['Thao tác', 'Actions'],
        ['Sửa', 'Edit'],
        ['Xem trước và sửa', 'Preview & Edit'],
        ['Xóa', 'Delete'],
        ['Hủy', 'Cancel'],
        ['← Trước', '← Prev'],
        ['Sau →', 'Next →'],
        ['Chọn nhiều ảnh / tệp', 'Select images / files'],
        ['Chọn tệp', 'Choose file'],
        ['Bảng Xem Trước Bài Đăng', 'Live Post Review Panel'],
        ['Hiển thị giống trang dự án · Click chữ để sửa · Dùng ▲ ▼ để đổi vị trí ảnh', 'Live project preview · Click text to edit · Use ▲ ▼ to reorder images'],
        ['Hiển thị giống bài đăng thực tế · Click chữ để sửa · Dùng ▲ ▼ để đổi vị trí ảnh', 'Live article preview · Click text to edit · Use ▲ ▼ to reorder images'],
        ['Nhập nhanh từ file Word (.docx)', 'Quick Import from Word (.docx)'],
        ['📄 Chọn file Word (.docx)', '📄 Choose Word (.docx)'],
        ['Tài khoản quản trị', 'Admin Accounts'],
        ['Thêm tài khoản', 'Add Account'],
        ['Tên đăng nhập', 'Username'],
        ['Vai trò', 'Role'],
        ['Chức vụ', 'Job Title'],
        ['Tạo tài khoản', 'Create Account'],
        ['Danh sách tài khoản', 'Account List'],
        ['Lưu quyền', 'Save Permissions'],
        ['Tùy chỉnh giao diện & Background', 'Customize Site Theme & Background'],
        ['Lưu giao diện', 'Save Theme'],
        ['Khôi phục mặc định', 'Reset to Default'],
        ['Cập nhật mật khẩu cá nhân', 'Update Personal Password'],
        ['Mật khẩu hiện tại', 'Current Password'],
        ['Lưu mật khẩu mới', 'Save New Password'],
        ['Đăng Nhập Admin', 'Admin Sign In'],
        ['Đăng nhập hệ thống', 'Sign In'],
        ['Quay lại trang chủ', 'Back to Home']
    ]);

    const enToVi = new Map(Array.from(viToEn.entries()).map(([vi, en]) => [en, vi]));

    const patternRules = {
        en: [
            [/^Năm thực hiện:\s*(.+)$/i, 'Year: $1'],
            [/^Năm xuất bản:\s*(.+)$/i, 'Published Year: $1'],
            [/^Năm:\s*(.+)$/i, 'Year: $1'],
            [/^Năm\s+(\d{4})$/i, 'Year $1'],
            [/^(\d+)\s+phút đọc$/i, '$1 min read'],
            [/^Cập nhật:\s*(.+)$/i, 'Updated: $1'],
            [/^Biên soạn:\s*(.+)$/i, 'Author: $1'],
            [/^Tác giả:\s*(.+)$/i, 'Authors: $1'],
            [/^Chủ nhiệm:\s*(.+)$/i, 'Lead: $1'],
            [/^Trang\s+(\d+)\s*\/\s*(\d+)$/i, 'Page $1 / $2'],
            [/^Xem Sản Phẩm Đã Hoàn Thành\s*\((\d+)\)$/i, 'View Completed Products ($1)'],
            [/^Tất cả\s*\((\d+)\)$/i, 'All ($1)'],
            [/^Dự án Robot\s*\((\d+)\)$/i, 'Robot Projects ($1)'],
            [/^Kiến thức chuyên sâu\s*\((\d+)\)$/i, 'Knowledge ($1)'],
            [/^Công bố khoa học\s*\((\d+)\)$/i, 'Publications ($1)'],
            [/^Tài liệu & SOP\s*\((\d+)\)$/i, 'Docs & SOP ($1)'],
            [/^Dự Án & Sản Phẩm Robot\s*\((\d+)\)$/i, 'Projects & Products ($1)'],
            [/^Nền Tảng Kiến Thức Chuyên Sâu\s*\((\d+)\)$/i, 'Knowledge Articles ($1)'],
            [/^Công Bố Khoa Học Quốc Tế\s*\((\d+)\)$/i, 'Scientific Publications ($1)'],
            [/^Tài Liệu Kỹ Thuật & SOP\s*\((\d+)\)$/i, 'Docs & SOP ($1)'],
            [/^Thêm\s+(dự án|bài viết|công bố|tài liệu)$/i, (_, t) => ({
                'dự án': 'Add project',
                'bài viết': 'Add article',
                'công bố': 'Add publication',
                'tài liệu': 'Add document'
            }[t.toLowerCase()] || _)],
            [/^Chỉnh sửa\s+(dự án|bài viết|công bố|tài liệu)$/i, (_, t) => ({
                'dự án': 'Edit project',
                'bài viết': 'Edit article',
                'công bố': 'Edit publication',
                'tài liệu': 'Edit document'
            }[t.toLowerCase()] || _)],
            [/^Danh sách\s+(dự án|bài viết|công bố|tài liệu)$/i, (_, t) => ({
                'dự án': 'Project list',
                'bài viết': 'Article list',
                'công bố': 'Publication list',
                'tài liệu': 'Document list'
            }[t.toLowerCase()] || _)],
            [/^Lưu\s+(dự án|bài viết|công bố|tài liệu)$/i, (_, t) => ({
                'dự án': 'Save project',
                'bài viết': 'Save article',
                'công bố': 'Save publication',
                'tài liệu': 'Save document'
            }[t.toLowerCase()] || _)]
        ],
        vi: [
            [/^Year:\s*(.+)$/i, 'Năm thực hiện: $1'],
            [/^Published Year:\s*(.+)$/i, 'Năm xuất bản: $1'],
            [/^Year\s+(\d{4})$/i, 'Năm $1'],
            [/^(\d+)\s+min read$/i, '$1 phút đọc'],
            [/^Updated:\s*(.+)$/i, 'Cập nhật: $1'],
            [/^Author:\s*(.+)$/i, 'Biên soạn: $1'],
            [/^Authors:\s*(.+)$/i, 'Tác giả: $1'],
            [/^Lead:\s*(.+)$/i, 'Chủ nhiệm: $1'],
            [/^Page\s+(\d+)\s*\/\s*(\d+)$/i, 'Trang $1 / $2'],
            [/^View Completed Products\s*\((\d+)\)$/i, 'Xem Sản Phẩm Đã Hoàn Thành ($1)'],
            [/^All\s*\((\d+)\)$/i, 'Tất cả ($1)'],
            [/^Robot Projects\s*\((\d+)\)$/i, 'Dự án Robot ($1)'],
            [/^Knowledge\s*\((\d+)\)$/i, 'Kiến thức chuyên sâu ($1)'],
            [/^Publications\s*\((\d+)\)$/i, 'Công bố khoa học ($1)'],
            [/^Docs & SOP\s*\((\d+)\)$/i, 'Tài liệu & SOP ($1)'],
            [/^Projects & Products\s*\((\d+)\)$/i, 'Dự Án & Sản Phẩm Robot ($1)'],
            [/^Knowledge Articles\s*\((\d+)\)$/i, 'Nền Tảng Kiến Thức Chuyên Sâu ($1)'],
            [/^Scientific Publications\s*\((\d+)\)$/i, 'Công Bố Khoa Học Quốc Tế ($1)'],
            [/^Add\s+(project|article|publication|document)$/i, (_, t) => ({
                'project': 'Thêm dự án',
                'article': 'Thêm bài viết',
                'publication': 'Thêm công bố',
                'document': 'Thêm tài liệu'
            }[t.toLowerCase()] || _)],
            [/^Edit\s+(project|article|publication|document)$/i, (_, t) => ({
                'project': 'Chỉnh sửa dự án',
                'article': 'Chỉnh sửa bài viết',
                'publication': 'Chỉnh sửa công bố',
                'document': 'Chỉnh sửa tài liệu'
            }[t.toLowerCase()] || _)],
            [/^Save\s+(project|article|publication|document)$/i, (_, t) => ({
                'project': 'Lưu dự án',
                'article': 'Lưu bài viết',
                'publication': 'Lưu công bố',
                'document': 'Lưu tài liệu'
            }[t.toLowerCase()] || _)]
        ]
    };

    function getLang() {
        try {
            const saved = localStorage.getItem(langKey);
            if (saved === 'en' || saved === 'vi') return saved;
        } catch { }
        return 'vi';
    }

    function translateText(text, targetLang) {
        const trimmed = text.trim();
        if (!trimmed) return text;
        const map = targetLang === 'en' ? viToEn : enToVi;
        const mapped = map.get(trimmed);
        if (mapped) return text.replace(trimmed, mapped);

        const rules = patternRules[targetLang] || [];
        for (const [regex, replacement] of rules) {
            if (regex.test(trimmed)) {
                return text.replace(trimmed, trimmed.replace(regex, replacement));
            }
        }
        return text;
    }

    window.robolabTranslate = text => translateText(text, getLang());
    const originalText = new WeakMap();

    function applyLanguage(lang) {
        root.lang = lang;
        document.title = document.title.split(' - ').map(part => translateText(part, lang)).join(' - ');

        const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT, {
            acceptNode(node) {
                const parent = node.parentElement;
                if (!parent || ['SCRIPT', 'STYLE', 'TEXTAREA', 'CODE', 'PRE'].includes(parent.tagName)) {
                    return NodeFilter.FILTER_REJECT;
                }
                if (parent.isContentEditable) return NodeFilter.FILTER_REJECT;
                return node.nodeValue && node.nodeValue.trim().length > 0
                    ? NodeFilter.FILTER_ACCEPT
                    : NodeFilter.FILTER_REJECT;
            }
        });

        const nodes = [];
        while (walker.nextNode()) nodes.push(walker.currentNode);
        nodes.forEach(node => {
            const saved = originalText.get(node);
            const next = lang === 'vi' && saved?.english === node.nodeValue
                ? saved.vietnamese
                : translateText(node.nodeValue, lang);
            if (lang === 'en' && next !== node.nodeValue) {
                originalText.set(node, { vietnamese: node.nodeValue, english: next });
            }
            if (next !== node.nodeValue) node.nodeValue = next;
        });

        document.querySelectorAll('[placeholder], [data-placeholder], [aria-label], [title], [alt]').forEach(el => {
            ['placeholder', 'data-placeholder', 'aria-label', 'title', 'alt'].forEach(attr => {
                const val = el.getAttribute(attr);
                if (val) {
                    const next = translateText(val, lang);
                    if (next !== val) el.setAttribute(attr, next);
                }
            });
        });

        document.querySelectorAll('[data-lang-label]').forEach(el => {
            el.textContent = lang === 'en' ? 'EN' : 'VI';
        });
    }

    document.addEventListener('DOMContentLoaded', () => {
        const current = getLang();
        if (current === 'en') applyLanguage('en');

        document.querySelectorAll('[data-lang-toggle]').forEach(btn => {
            btn.addEventListener('click', () => {
                const next = getLang() === 'en' ? 'vi' : 'en';
                try { localStorage.setItem(langKey, next); } catch { }
                applyLanguage(next);
            });
        });
    });
})();
