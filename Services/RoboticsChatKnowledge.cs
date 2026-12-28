using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace web_robotics.Services;

public class RoboticsChatKnowledge(RoboticsDataService data)
{
    private enum Section { All, Projects, Blog, Docs, Research }
    private sealed record Entry(Section Section, string Title, string Url, string Summary, string Keywords,
        string Details, string? Answer = null);

    private static readonly Regex Fillers = new(
        @"\b(du an|san pham|de tai|bai viet|blog tuan|tai lieu|bao cao|tai ve|tai o dau|bai bao|cong bo( khoa hoc)?|" +
        @"chinh sach|quy chuan|sop|(nguoi |ai )?phu trach( chinh)?( la ai)?|tac gia( la ai)?|cong nghe|thong so|cau hinh|phan cung|ky thuat|" +
        @"giai thich|noi dung|nguyen ly|hoat dong|chi tiet|lien quan|moi nhat|gan day|hien nay|noi bat|tat ca|" +
        @"(da )?hoan thanh|tien do|tinh trang|giai doan|danh sach|gioi thieu|tim hieu|thu vien|kien thuc|su dung|mo ta)\b",
        RegexOptions.NonBacktracking);
    private static readonly HashSet<string> StopWords = new(
        ("xin chao ban toi minh em cho hoi giup muon can biet tim them ve co la gi nao o dau " +
         "cua va voi trong cac nhung mot duoc khong the xem nay do no con nhu sao dang dung de lam " +
         "lab robolab phong robot robotics projects project blog slide download publication tai doc").Split(' '));

    public ChatbotResponse Search(string message, IReadOnlyList<ChatTurn> history)
    {
        var query = Normalize(message);
        if (query is "" or "xin chao" or "xin chao ban" or "chao" or "chao ban" or "hello" or "hi" or "help" or "tro giup" or "ban co the lam gi" or "ban la ai")
            return new()
            {
                Reply = "Chào bạn! Mình có thể tìm dự án, bài Blog Tuần, tài liệu và công bố của RoboLab. Bạn muốn tìm hiểu chủ đề nào?",
                Suggestions = ["Các dự án của Lab", "Bài viết mới nhất", "Tài liệu phòng Lab"]
            };
        if (query is "cam on" or "cam on ban" or "thanks")
            return new() { Reply = "Rất vui được giúp bạn!", Suggestions = ["Các dự án", "Blog Tuần"] };

        var section = GetSection(query);
        var terms = Terms(query, message);
        // Only use a prior user question to resolve a reference, never an assistant's claims.
        if (terms.Length == 0 && Has(query, "no", "nay", "do", "them", "con", "thong so", "cong nghe",
            "phu trach", "tac gia", "cau hinh", "phan cung", "chi tiet", "tai o dau", "lien quan", "tien do", "tinh trang"))
        {
            foreach (var turn in history.Reverse().Where(t => t.Role == "user").Take(4))
            {
                var prior = Normalize(turn.Text);
                terms = Terms(prior, turn.Text);
                if (terms.Length == 0) continue;
                // Articles use short project tags, even when the question came from a full page title.
                var projectTag = terms.FirstOrDefault(term => term is "agv" or "oia" or "filmbot" or "vr");
                if (projectTag != null) terms = [projectTag];
                if (section == Section.All) section = GetSection(prior);
                break;
            }
        }
        if (terms.Length == 0 && Has(query, "phu trach", "thong so", "cau hinh", "tien do", "du an nay"))
            return new()
            {
                Reply = "Bạn đang hỏi về dự án nào của RoboLab?",
                Suggestions = ["Robot AGV", "Platform OIA", "Filmbot", "Tái tạo 3D"]
            };

        var explanation = section == Section.All ? Explain(query) : null;
        if (explanation != null) terms = explanation.Value.Terms;
        var ranked = Catalog(section, query)
            .Select(entry => (Entry: entry, Score: Score(entry, query, terms)))
            .Where(hit => hit.Score > 0)
            .OrderByDescending(hit => hit.Score)
            .Take(4).ToList();
        var best = ranked.FirstOrDefault().Score;
        var matches = ranked.Where(hit => hit.Score * 2 >= best).Select(hit => hit.Entry).ToList();
        var response = new ChatbotResponse
        {
            Sources = matches.Select(item => new ChatSource(Plain(item.Title, 160), item.Url,
                Plain($"{item.Summary} {item.Details}", 600))).ToList(),
            RelatedLinks = matches.Select(item => item.Url).Distinct().ToList(),
            Suggestions = ["Các dự án", "Blog Tuần", "Tài liệu phòng Lab"]
        };
        if (explanation != null)
        {
            response.Reply = explanation.Value.Reply;
            if (matches.Count == 0) response.RelatedLinks.Add("/Knowledge");
            return response;
        }
        if (matches.Count == 0)
        {
            var (label, link) = section switch
            {
                Section.Projects => ("dự án", "/Projects"),
                Section.Blog => ("bài viết", "/Knowledge"),
                Section.Docs => ("tài liệu", "/Docs"),
                Section.Research => ("công bố khoa học", "/Research"),
                _ => ("thông tin", "/Search")
            };
            response.Reply = $"Mình chưa tìm thấy {label} phù hợp trên RoboLab. Bạn có thể cho mình tên dự án hoặc một từ khóa cụ thể hơn không?";
            response.RelatedLinks.Add(link);
            return response;
        }

        var first = matches[0];
        if (first.Section == Section.Projects && terms.Length > 0)
        {
            response.Reply = $"{response.Sources[0].Title}\n{(first.Answer == null ? response.Sources[0].Excerpt : Plain(first.Answer, 450))}";
            response.Suggestions = ["Tài liệu của dự án này", "Bài viết về dự án này", "Các dự án"];
        }
        else if (first.Section == Section.Blog && (matches.Count == 1 || Has(query, "giai thich", "chi tiet")))
        {
            response.Reply = $"{response.Sources[0].Title}\n{response.Sources[0].Excerpt}";
        }
        else
        {
            response.Reply = string.Join("\n\n", matches.Select(item => item.Section == Section.Docs
                ? $"• {Plain(item.Title, 160)}" : $"{Plain(item.Title, 160)}\n{Plain(item.Summary, 180)}"));
            if (first.Section == Section.Docs)
                response.Reply += "\n\nMở mục Tài liệu và chọn “Tải về” ở tài liệu bạn cần.";
        }
        return response;
    }

    // Read only public catalog fields. RoboticsDataService keeps the published article filter in place.
    private IEnumerable<Entry> Catalog(Section section, string query)
    {
        if (section is Section.All or Section.Projects)
        {
            foreach (var p in data.GetProjects())
            {
                if (Has(query, "hoan thanh") && !p.IsCompletedProduct) continue;
                var lead = string.IsNullOrWhiteSpace(p.LeadResearcher) ? "" : $"{p.LeadResearcher} phụ trách chính.";
                var tech = string.IsNullOrWhiteSpace(p.TechStack) ? "" : $"Dự án sử dụng {p.TechStack}.";
                var status = p.Year > 0 ? $"{p.Status} ({p.Year})." : p.Status;
                var answer = Has(query, "phu trach") ? lead
                    : Has(query, "thong so", "cau hinh", "phan cung") ? p.Specifications
                    : Has(query, "cong nghe") ? tech
                    : Has(query, "tinh trang", "tien do", "giai doan") ? status
                    : Has(query, "hoat dong", "nguyen ly", "de lam gi", "la gi") ? p.ShortDescription
                    : null;
                if (answer != null && string.IsNullOrWhiteSpace(answer))
                    answer = "Hồ sơ công khai của dự án chưa ghi thông tin này.";
                yield return new(Section.Projects, p.Title, $"/Projects/Detail/{Uri.EscapeDataString(p.Slug)}",
                    p.ShortDescription, $"{p.Slug} {p.Category} {p.Year}", $"{status} {lead} {tech} {p.Specifications}", answer);
            }
        }
        if (section is Section.All or Section.Blog)
        {
            foreach (var a in data.GetKnowledgeArticles())
            {
                if (RoboticsDataService.IsExample(a)) continue;
                var intro = a.ContentMarkdown.Split('\n', 4, StringSplitOptions.TrimEntries)
                    .FirstOrDefault(line => line.Length > 0 && char.IsLetterOrDigit(line[0]));
                yield return new(Section.Blog, a.Title, $"/Knowledge/Detail/{Uri.EscapeDataString(a.Slug)}",
                    a.Summary, $"{a.Category} {string.Join(' ', a.Tags)}", $"{a.Author} {a.PublishedDate}. {Plain(intro, 350)}");
            }
        }
        if (section is Section.All or Section.Docs)
        {
            foreach (var d in data.GetLabDocs())
            {
                var labels = Normalize($"{d.Title} {d.Category}");
                if (Has(query, "sop", "quy chuan", "chinh sach") && !Has(labels, "sop", "quy chuan", "chinh sach")) continue;
                if (Has(query, "slide", "bao cao") &&
                    !(Has(query, "slide") && Has(labels, "slide", "pptx")) &&
                    !(Has(query, "bao cao") && Has(labels, "bao cao"))) continue;
                yield return new(Section.Docs, d.Title, $"/Docs#doc-{d.Id}", d.Description, d.Category, $"{d.Version} {d.TargetAudience}");
            }
        }
        if (section is Section.All or Section.Research)
        {
            foreach (var r in data.GetPublications())
                yield return new(Section.Research, r.Title, $"/Research#paper-{r.Id}",
                    $"{r.Authors} ({r.Year}). {r.JournalOrConference}.", $"{r.Category} {r.Doi}", r.Abstract);
        }
    }

    private static int Score(Entry entry, string query, string[] terms)
    {
        var title = Normalize(entry.Title);
        if (title.Length > 0 && Has(query, title)) return 1000;
        if (terms.Length == 0) return GetSection(query) == Section.All ? 0 : 1;
        var tags = Normalize(entry.Keywords);
        var body = Normalize(Plain($"{entry.Summary} {entry.Details}", 1000));
        var score = 0;
        var hits = 0;
        foreach (var term in terms)
        {
            var weight = Has(title, term) ? 8 : Has(tags, term) ? 4 : Has(body, term) ? 2 : 0;
            if (weight > 0) hits++;
            score += weight;
        }
        // A single shared word in a longer question is usually incidental.
        if (hits * 2 < terms.Length || (hits < terms.Length && score == hits * 2)) return 0;
        return entry.Section switch
        {
            Section.Projects => score + 2,
            Section.Docs => score / 2,
            _ => score
        };
    }

    private static Section GetSection(string query)
    {
        if (Has(query, "bai bao", "cong bo", "ieee", "ma doi", "publication")) return Section.Research;
        if (Has(query, "blog", "bai viet", "kien thuc", "noi dung")) return Section.Blog;
        if (Has(query, "tai lieu", "bao cao", "slide", "download", "tai ve", "tai o dau", "chinh sach", "quy chuan", "sop")) return Section.Docs;
        if (Has(query, "du an", "san pham", "de tai", "projects", "project", "phu trach", "thong so", "cong nghe", "cau hinh", "tien do")) return Section.Projects;
        return Section.All;
    }

    private static (string Reply, string[] Terms)? Explain(string query)
    {
        if (Has(query, "slam", "lap ban do"))
            return ("SLAM giúp robot vừa dựng bản đồ vừa ước lượng vị trí trên bản đồ đó. Robot đối chiếu dữ liệu cảm biến mới với những gì đã quan sát. Khi nhận ra một nơi từng đi qua, nó có thể hiệu chỉnh sai số tích lũy trên quãng đường đã đi.", ["slam"]);
        if (Has(query, "ros2", "middleware"))
            return ("ROS 2 cho phép các mô-đun robot tìm thấy nhau và trao đổi dữ liệu mà không cần roscore như ROS 1. Với QoS, bạn có thể ưu tiên dữ liệu cảm biến mới nhất hoặc yêu cầu truyền tin cậy cho từng kênh.", ["ros2"]);
        if (Has(query, "foc", "bldc"))
            return ("FOC là phương pháp điều khiển định hướng từ trường. Bộ điều khiển biến đổi dòng điện ba pha sang hai thành phần trên hệ trục quay theo rôto. Nhờ đó có thể điều chỉnh riêng từ thông và mô-men của động cơ.", ["foc", "bldc"]);
        if (Has(query, "dong hoc", "kinematics"))
            return ("Động học thuận tính vị trí và hướng của đầu công tác từ thông số các khớp. Động học nghịch tìm các giá trị khớp để đạt vị trí và hướng mong muốn. Một tư thế có thể có nhiều nghiệm hoặc nằm ngoài tầm với.", ["dong hoc", "kinematics"]);
        return null;
    }

    private static string[] Terms(string query, string original)
    {
        var askingWho = Has(query, "phu trach", "tac gia") && !original.Contains("AI", StringComparison.Ordinal);
        return Fillers.Replace(query, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length > 1 && !StopWords.Contains(word) && !(askingWho && word == "ai"))
            .Distinct().Take(16).ToArray();
    }

    private static bool Has(string text, params string[] phrases) =>
        phrases.Any(phrase => $" {text} ".Contains($" {phrase} ", StringComparison.Ordinal));

    private static string Normalize(string value)
    {
        var buffer = new StringBuilder();
        foreach (var c in value.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) buffer.Append(c == 'đ' ? 'd' : c);
            else if (buffer.Length > 0 && buffer[^1] != ' ') buffer.Append(' ');
        }
        return buffer.ToString().Trim().Replace("ros 2", "ros2").Replace("xe quay phim tu hanh", "filmbot");
    }

    private static string Plain(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var text = Regex.Replace(value, @"\s+", " ").Trim();
        if (text.Length <= max) return text;
        var end = char.IsHighSurrogate(text[max - 2]) ? max - 2 : max - 1;
        return text[..end].TrimEnd() + "…";
    }
}
