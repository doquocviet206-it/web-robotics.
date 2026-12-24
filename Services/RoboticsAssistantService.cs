namespace web_robotics.Services;

public class ChatbotResponse
{
    public string Reply { get; set; } = string.Empty;
    public List<string> RelatedLinks { get; set; } = new();
    public List<string> Suggestions { get; set; } = new();
}

public class RoboticsAssistantService(RoboticsDataService data)
{
    public ChatbotResponse ProcessQuery(string query)
    {
        var text = query?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return new ChatbotResponse
            {
                Reply = "Bạn muốn tìm dự án, bài Blog Tuần hay tài liệu của Lab Robotics và Tự động hóa?",
                Suggestions = ["Robot AGV", "Platform OIA", "Filmbot", "Tài liệu phòng Lab"]
            };
        }

        if (HasAny(text, "chính sách", "quy chuẩn", "sop"))
        {
            var policies = data.GetLabDocs().Where(doc => HasAny(doc.Category, "SOP", "Chính sách")).ToList();
            return new ChatbotResponse
            {
                Reply = policies.Count > 0
                    ? string.Join("\n", policies.Select(doc => $"{doc.Title}: {doc.Description}"))
                    : "Mục Tài liệu chưa có văn bản chính sách phòng Lab.",
                RelatedLinks = ["/Docs"]
            };
        }

        if (HasAny(text, "công bố khoa học", "bài báo", "ieee"))
        {
            var publications = data.GetPublications().Take(3).ToList();
            return new ChatbotResponse
            {
                Reply = publications.Count > 0
                    ? string.Join("\n", publications.Select(publication => $"{publication.Title} ({publication.Year})"))
                    : "Website chưa có công bố khoa học của Lab.",
                RelatedLinks = ["/Research"]
            };
        }

        var projects = data.GetProjects().Where(project =>
            ContainsEitherWay(project.Title, text) || ContainsEitherWay(project.Slug, text) ||
            project.ShortDescription.Contains(text, StringComparison.OrdinalIgnoreCase) ||
            project.TechStack.Contains(text, StringComparison.OrdinalIgnoreCase)).Take(2);
        var articles = data.GetKnowledgeArticles().Where(article =>
            ContainsEitherWay(article.Title, text) || article.Summary.Contains(text, StringComparison.OrdinalIgnoreCase) ||
            article.Tags.Any(tag => tag.Equals(text, StringComparison.OrdinalIgnoreCase))).Take(2);

        var results = projects.Select(project => (project.Title, Summary: project.ShortDescription, Url: $"/Projects/Detail/{project.Slug}"))
            .Concat(articles.Select(article => (article.Title, article.Summary, Url: $"/Knowledge/Detail/{article.Slug}")))
            .ToList();

        if (results.Count > 0)
        {
            return new ChatbotResponse
            {
                Reply = string.Join("\n\n", results.Select(result => $"**{result.Title}**\n{result.Summary}")),
                RelatedLinks = results.Select(result => result.Url).ToList()
            };
        }

        if (HasAny(text, "tài liệu", "báo cáo", "slide", "download"))
        {
            return new ChatbotResponse
            {
                Reply = "Bạn có thể tải báo cáo và slide dự án trong mục Tài liệu. Bản PDF của các bài Blog Tuần nằm trong từng bài viết.",
                RelatedLinks = ["/Docs", "/Knowledge"]
            };
        }

        if (HasAny(text, "slam", "lập bản đồ"))
            return Explain("SLAM giúp robot vừa ước lượng vị trí của chính mình vừa dựng bản đồ môi trường từ dữ liệu cảm biến.", "/Knowledge?category=SLAM");

        if (HasAny(text, "ros 2", "ros2", "middleware"))
            return Explain("ROS 2 cho phép các mô-đun của robot trao đổi dữ liệu mà không phụ thuộc vào một tiến trình roscore. Chính sách QoS giúp cấu hình cách truyền và lưu thông điệp cho từng luồng dữ liệu.", "/Knowledge?category=ROS");

        if (HasAny(text, "foc", "bldc"))
            return Explain("Điều khiển định hướng từ trường (FOC) biểu diễn dòng stator trên hai trục quay đồng bộ với rotor để điều chỉnh thành phần tạo mô-men và thành phần từ thông.", "/Knowledge?search=%C4%91%E1%BB%99ng%20c%C6%A1");

        if (HasAny(text, "động học", "kinematics"))
            return Explain("Động học thuận tính chuyển động của robot từ các biến điều khiển. Động học nghịch tìm các biến điều khiển để tạo ra chuyển động mong muốn.", "/Knowledge?category=%C4%90i%E1%BB%81u%20khi%E1%BB%83n");

        return new ChatbotResponse
        {
            Reply = "Bạn có thể tra cứu theo tên dự án hoặc chủ đề kỹ thuật.",
            RelatedLinks = ["/Projects", $"/Knowledge?search={Uri.EscapeDataString(text)}"],
            Suggestions = ["Robot AGV", "Platform OIA", "Filmbot", "SLAM"]
        };
    }

    private static bool HasAny(string text, params string[] terms) =>
        terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));

    private static ChatbotResponse Explain(string reply, string link) => new() { Reply = reply, RelatedLinks = [link] };

    private static bool ContainsEitherWay(string value, string query) =>
        value.Length > 0 && (value.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            query.Contains(value, StringComparison.OrdinalIgnoreCase));
}
