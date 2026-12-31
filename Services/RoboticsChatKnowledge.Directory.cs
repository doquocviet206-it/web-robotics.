using System.Text.RegularExpressions;
using web_robotics.Models;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    // Public project records have a research/completion status, not a deployment
    // flag. A completed prototype is not evidence of use outside the lab.
    private static readonly Regex Deployment = new(
        @"\b(?:(?:da |tung )?(?:duoc )?(?:trien khai|(?:dua|di) vao (?:su dung|hoat dong|van hanh)|(?:ung dung|ap dung) (?:vao |trong )?thuc te)" +
        @"(?: trong thuc te| thuc te| ngoai thuc te)?|deployed|in production)\b", RegexOptions.NonBacktracking);
    private static readonly Regex Ongoing = new(
        @"\b(?:(?:dang|hien dang|van dang) (?:duoc )?(?:trien khai|thuc hien|nghien cuu|lam|phat trien|thu nghiem)|chua hoan thanh|ongoing|active|in progress)\b",
        RegexOptions.NonBacktracking);
    private static readonly Regex Finished = new(
        @"\b(?:(?:da )?(?:duoc )?(?:hoan thanh|hoan tat|hoan thien|nghiem thu)|complete|completed|finished|done)\b",
        RegexOptions.NonBacktracking);
    private static readonly Regex ProjectNoun = new(@"\b(du an|san pham|de tai|projects?)\b", RegexOptions.NonBacktracking);
    private static readonly Regex RequestedNumber = new(@"\b(?<n>[1-9]\d*|mot|hai|ba|bon) (?<noun>du an|san pham|de tai|projects?)\b",
        RegexOptions.NonBacktracking);
    private static readonly Regex CountWords = new(@"\b(bao nhieu|may|so luong|tong so|how many) (du an|san pham|de tai|projects?)\b", RegexOptions.NonBacktracking);
    private static readonly Regex ProjectProgress = new(
        @"\b(?:du an|san pham|de tai) (?:nao )?(?:da|dang|tung|sap|se|duoc|hien|moi|con|chua)\b",
        RegexOptions.NonBacktracking);

    private static bool RequestsDeployment(string query) => Deployment.IsMatch(query) && !Ongoing.IsMatch(query);

    private static bool FeaturedOnly(string query) => Has(query, "noi bat", "duoc ghim", "featured", "pinned");

    // Follow the order visible on the homepage, including the administrator's pins.
    private List<Entry> HomepageProjects(string query, string field = "")
    {
        var projects = FeaturedOnly(query) ? LabOverviewViewModel.SelectFeatured(Projects) :
            Projects.OrderByDescending(p => p.Year).ToList();
        return Catalog(Section.Projects, field, projects).ToList();
    }

    private ChatbotResponse? ProjectDirectory(string query)
    {
        if (!ProjectNoun.IsMatch(query) || AsksLead(query) || IsComparison(query)) return null;

        // Extract independent slots before navigation removes prepositions. Keep
        // unknown words so a different subject can never open the whole catalog.
        var ongoing = Ongoing.IsMatch(query);
        var finished = Finished.IsMatch(Ongoing.Replace(query, " "));
        var deployed = RequestsDeployment(query);
        var count = CountWords.IsMatch(query) || Has(query, "how many");
        var number = RequestedNumber.Match(query);
        var remainder = number.Success ? RequestedNumber.Replace(query, match => match.Groups["noun"].Value) : query;
        remainder = Deployment.Replace(Finished.Replace(Ongoing.Replace(remainder, " "), " "), " ");
        remainder = Regex.Replace(remainder, @"\b((?:da|tung) (?:duoc )?(?:lam|thuc hien|phat trien)|da dang|cong khai)\b",
            " ", RegexOptions.NonBacktracking);
        if (English) remainder = Regex.Replace(remainder, @"\b(how many|does|do|have|has|been|are|there|the|what|which|any|you|your|at|in|all|currently|available|public|here|listed)\b", " ");
        var featured = FeaturedOnly(query);
        var homepage = featured || Has(query, "trang chu", "homepage", "home page");
        if (homepage)
            remainder = Regex.Replace(remainder, @"\b(?:(?:(?:on|tren)\s+)?(?:homepage|home page|trang chu)|featured|pinned|duoc ghim)\b", " ");
        var subject = NavigationSubject(CountWords.Replace(remainder, "$2"));
        var topic = string.Join(' ', ProjectNoun.Replace(subject, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (deployed && topic.Length == 0 && Has(query, "lam sao", "lam the nao", "huong dan", "cach trien khai", "nhu the nao"))
            return new() { Mode = "clarify", Reply = English ? "Are you asking how to deploy a specific project or which projects are ongoing?" : "Bạn muốn tìm hiểu cách triển khai dự án nào, hay xem các dự án Lab đang thực hiện?",
                Suggestions = ["Dự án đang nghiên cứu", "Liên hệ chuyển giao dự án"] };
        if (topic is "nghien cuu" or "hien" or "khong" or "roi" or "roi khong" or "roi chua" or "ma") topic = "";
        if (topic.Length > 0)
        {
            // Only consume a specific topic when the request explicitly asks
            // for a list. Named facts, instructions and comparisons go elsewhere.
            if (count || !Has(query, "liet ke", "danh sach", "mot so", "1 so", "vai", "goi y", "ke ten", "cac", "nhung") &&
                !number.Success) return null;
            topic = Regex.Replace(topic, @"^(?:ve |thuoc |lien quan den |linh vuc )+", "", RegexOptions.NonBacktracking);
            if (!IsLabTopic(topic) && !MatchesPublicTopic("du an " + topic, topic)) return null;
        }
        if (homepage && topic.Length == 0 && !deployed && !ongoing && !finished)
        {
            var visible = HomepageProjects(query);
            var introText = featured
                ? T($"Trang chủ có {visible.Count} dự án nổi bật.", $"The homepage features {visible.Count} projects.")
                : T($"Trang chủ hiển thị {visible.Count} dự án.", $"The homepage lists {visible.Count} projects.");
            return Links(introText, "Trang chủ", featured && visible.Count > 0 ? "/#featured-highlights" : "/#featured-projects",
                entries: visible.Count > 0 ? visible : null, limit: 4);
        }
        if (ongoing && finished) return null;
        if (count && !deployed && !ongoing && !finished && !English) return null;

        var filter = finished ? "hoan thanh" : ongoing ? "dang nghien cuu" : "";
        const string disclosure = "RoboLab chưa công bố thông tin xác nhận dự án nào đã được đưa vào vận hành thực tế.";
        if (count)
            return deployed ? Links(disclosure, "Xem tất cả dự án", "/Projects") : Statistics("bao nhieu du an " + filter);
        var url = finished ? "/Projects/Completed" : ongoing
            ? "/Projects?status=" + Uri.EscapeDataString("Đang nghiên cứu") : "/Projects";
        var label = finished ? "Sản phẩm hoàn thành" : ongoing ? "Xem dự án đang nghiên cứu" : "Xem tất cả dự án";
        var intro = finished ? "Các sản phẩm đã hoàn thành của RoboLab" : ongoing
            ? "Các dự án đang nghiên cứu của RoboLab" : "Một số dự án của RoboLab";
        var terms = Terms(topic, topic);
        var items = topic.Length == 0 ? Catalog(Section.Projects, filter).ToList()
            : Rank(Section.Projects, (filter + " " + topic).Trim(), terms.Length > 0 ? terms : [topic], true);
        if (items.Count == 0)
            return Links(deployed ? disclosure : finished ? "RoboLab chưa có sản phẩm hoàn thành phù hợp trong danh mục công khai."
                : "Chưa có dự án phù hợp trong danh mục công khai của RoboLab.", label, url);

        var limit = number.Groups["n"].Value switch
        {
            "mot" => 1, "hai" => 2, "ba" => 3, "bon" => 4,
            var n when int.TryParse(n, out var amount) => Math.Min(amount, 4),
            _ => Has(query, "mot so", "vai", "some", "a few") ? 3 : 4
        };
        if (deployed)
        {
            var scope = Projects.All(p => Normalize(p.Status) == "dang nghien cuu") ? "đang nghiên cứu" : "đã công bố";
            intro = English ? $"Here are {Math.Min(limit, items.Count)} published projects. RoboLab has not confirmed any real-world deployments." : $"Dưới đây là {Math.Min(limit, items.Count)} dự án RoboLab {scope}. Website chưa xác nhận dự án nào đã được đưa vào vận hành thực tế.";
        }
        return Links(intro, label, url, entries: items, limit: limit);
    }

    private ChatbotResponse? LabInformation(string query, string subject)
    {
        if (Has(query, "bao nhieu nguoi", "may nguoi", "quy mo nhan su", "how many people") ||
            subject is "thanh vien" or "doi ngu" or "nhan su" or "members" or "team")
            return Statistics("bao nhieu thanh vien");
        if (Has(query, "facilities", "equipment", "inside robolab", "ben trong", "hinh anh", "khong gian lab", "hinh chup", "co so vat chat", "trang thiet bi"))
            return Links(English ? "See the Filmbot prototype and AGV trials in the RoboLab photo gallery." : "Nhóm thiết kế, chế tạo và thử nghiệm robot tại Lab. Bạn có thể xem hình ảnh nguyên mẫu FilmBot và buổi thử nghiệm xe AGV.",
                "Bên trong RoboLab", "/#lab-space-title");
        if (Has(query, "research fields", "research areas", "focus on", "linh vuc", "huong nghien cuu", "mang nghien cuu", "nghien cuu ve gi", "nghien cuu nhung mang",
            "tap trung vao gi", "nghien cuu nhung gi", "chuyen ve gi"))
            return Answer(Action.Fields);
        if (Has(query, "where is", "located", "location", "address", "o dau", "nam o", "dia chi", "vi tri", "duong den", "duong di") && !IsLabTopic(subject))
            return Answer(Action.Contact);
        var missing = Has(query, "thanh lap", "ra doi", "lich su", "founded", "established") ? T("năm thành lập", "the founding year") :
            Has(query, "thuoc truong", "truc thuoc", "cua truong", "affiliation", "university") ? T("đơn vị chủ quản", "the parent institution") :
            Has(query, "truong phong", "truong lab", "lanh dao", "quan ly lab") ||
                AsksLead(query) && !IsLabTopic(subject) && !MatchesPublicTopic(subject, query) ? T("người phụ trách phòng Lab", "who runs RoboLab") :
            Has(query, "opening hours", "working hours", "hours", "gio mo cua", "mo cua", "dong cua", "gio lam viec", "lich lam viec") ? T("giờ làm việc", "opening hours") :
            Has(query, "tham quan", "den tham", "visit", "tour") ? T("lịch tham quan", "visiting times") : null;
        if (missing == null) return null;
        return Links(English ? $"I couldn’t find published information about {missing}. You can ask the lab on the contact page." :
            $"Mình chưa tìm thấy thông tin công khai về {missing} trên website. Bạn có thể kiểm tra thêm ở mục **Liên hệ và hợp tác**.",
            "Liên hệ và hợp tác", "/Home/Contact");
    }
}
