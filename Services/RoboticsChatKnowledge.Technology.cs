using System.Text.RegularExpressions;
using web_robotics.Models;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    // Require an explicit technology and a project/list intent. "Ai phụ trách?"
    // asks for a person, and a mention of the assistant "RoboLab AI" is not a filter.
    private ChatbotResponse? ProjectsByTechnology(string query, IReadOnlyList<ChatTurn> history)
    {
        if (GetSection(query) is not (Section.All or Section.Projects) || IsComparison(query) ||
            Has(query, "dang du an", "tao du an", "submit", "publish", "post", "create", "contact", "lien he")) return null;
        var ai = Has(query, "tri tue nhan tao", "artificial intelligence", "cong nghe ai", "dung ai") ||
            query.EndsWith("du an ai", StringComparison.Ordinal) ||
            Has(query, "ai") && !Has(query, "ai phu trach", "ai la", "la ai", "ai lam", "ai tao", "ai dang", "cua ai", "ai dung", "ai su dung", "do ai", "ai quan ly");
        var term = ai ? "ai" : new[] { "ros2", "slam", "lidar", "mqtt", "nav2", "plc", "opencv", "computer vision",
            "thi giac may tinh", "cv", "machine learning", "hoc may", "ml" }.FirstOrDefault(t => Has(query, t));
        if (term == null) return null;
        var asksProjects = ProjectNoun.IsMatch(query);
        var follow = Has(query, "which ones", "which of", "which use", "it", "those", "these", "cai nao", "trong so", "du an nay", "du an do", "no") ||
            query is "ai" or "con ai" or "dung ai" or "use ai";
        if (!asksProjects && (!ai || AsksLead(query))) return null;
        if (!asksProjects && !follow && !Has(query, "use", "uses", "using", "dung", "ung dung", "tich hop", "agv", "vr", "3d", "filmbot", "oia")) return null;
        var entries = HomepageProjects(query, AsksLead(query) ? "phu trach" : "");
        var names = Regex.Replace(query, @"\b(?:ai|ml|cv)\b", " ");
        var named = entries.Where(e => NamesProject(names, e)).ToList();
        var referenced = history.LastOrDefault(t => t.Role == "model")?.References;
        var candidates = named.Count > 0 ? named :
            follow && referenced is { Length: > 0 } ? PreviousItems(referenced, query).Where(e => e.Section == Section.Projects).ToList() : [];
        if (!asksProjects && candidates.Count == 0 && !Has(query, "which ones", "which use")) return null;
        if (candidates.Count == 0) candidates = entries;
        if (named.Count == 0 && Has(query, "it", "du an nay", "du an do", "no") && candidates.Count > 1)
            return AskWhich(candidates, query, T("Dự án ứng dụng AI ", "AI use in "));
        if (RequestsDeployment(query)) return ProjectDirectory("du an da trien khai thuc te");
        var key = term switch
        {
            "cv" or "thi giac may tinh" => "computer vision",
            "ml" or "hoc may" => "machine learning",
            _ => term
        };
        var label = key switch { "ros2" => "ROS 2", "computer vision" => "Computer Vision", "machine learning" => "Machine Learning", _ => key.ToUpperInvariant() };
        var negative = Has(query, "khong dung", "khong su dung", "khong ung dung", "khong co", "without", "not use", "don t use", "doesn t use", "non ai");
        var ongoing = Ongoing.IsMatch(query);
        var completed = !ongoing && Finished.IsMatch(query);
        var response = new ChatbotResponse { Mode = "browse" };
        var lines = new List<string>();
        var records = Projects.ToDictionary(ProjectUrl);
        foreach (var entry in candidates)
        {
            var p = records[entry.Url];
            if (ongoing && Normalize(p.Status) != "dang nghien cuu" || completed && !p.IsCompletedProduct) continue;
            string? evidence;
            if (ai)
            {
                evidence = ProjectTechnology.AiEvidence(p);
                if (evidence != null) evidence = AiUse(p, evidence);
            }
            else
            {
                var text = SiteSearchQuery.Key($"{p.TechStack} {p.Category} {p.ShortDescription} {p.Specifications} {string.Join(' ', p.KeyFeatures)} {ProjectTechnology.Body(p)}");
                evidence = Has(text, key) ? label : null;
            }
            if (negative)
                evidence = evidence == null ? T($"Chưa có thông tin xác nhận sử dụng {label}.", $"Use of {label} is unconfirmed.") : null;
            if (evidence == null) continue;
            if (AsksLead(query)) evidence = Display(entry.Answer ?? "Hồ sơ công khai của dự án chưa ghi thông tin này.");
            if (Has(query, "trang thai", "tien do", "tinh trang") && !string.IsNullOrEmpty(p.Status))
                evidence = $"{Display(p.Status)}. {evidence}";
            var title = Plain(Display(p.Title), 160);
            lines.Add($"**{title}** — {evidence}");
            response.Sources.Add(new(title, entry.Url, evidence ?? ""));
            response.RelatedLinks.Add(entry.Url);
        }
        if (lines.Count == 0)
        {
            var subject = candidates.Count == 1 ? Display(candidates[0].Title) : T("nhóm dự án này", "these projects");
            if (completed || ongoing)
            {
                response.Reply = completed
                    ? T($"Không có dự án đã hoàn thành nào khớp với bộ lọc {label}.", $"No completed projects match the {label} filter.")
                    : T($"Không có dự án đang nghiên cứu nào khớp với bộ lọc {label}.", $"No ongoing projects match the {label} filter.");
                return response;
            }
            if (negative)
            {
                response.Reply = T("Không tìm thấy hồ sơ phù hợp với điều kiện này.", "No public record matches that filter.");
                return response;
            }
            response.Reply = T($"Hồ sơ công khai chưa xác nhận {subject} sử dụng {label}.",
                $"The public records do not confirm the use of {label} by {subject}.");
            if (candidates.Count == 1)
            {
                var item = candidates[0];
                response.Sources.Add(new(subject, item.Url, item.Summary));
                response.RelatedLinks.Add(item.Url);
                if (ai && records[item.Url].Slug == "lab-robot-agv" && Projects.Any(p => p.Slug == "lab-platform-oia"))
                    response.Reply += T(" Trong thử nghiệm OIA, xe nhận cảnh báo từ hệ thống camera AI bên ngoài.",
                        " In the OIA trial the AGV received alerts from an external AI camera system.");
            }
            return response;
        }
        var count = lines.Count;
        var intro = T($"{count} dự án có sử dụng {label} theo hồ sơ công khai.",
            count == 1 ? $"One published project uses {label}." : $"{count} published projects use {label}.");
        if (negative) intro = T($"Có {count} dự án chưa xác nhận sử dụng {label} trong hồ sơ công khai.",
            $"These records do not confirm {label} use. This does not rule it out.");
        response.Reply = intro + "\n\n" + string.Join("\n\n", lines);
        return response;
    }

    // These explanations correspond to the public chapters, including Filmbot report §3.4.
    // New CMS projects qualify by their content, without needing a slug in this switch.
    private string AiUse(ProjectItem p, string evidence) => p.Slug switch
    {
        "lab-platform-oia" => T("Camera và máy chủ AI theo dõi người và AGV để OIA cảnh báo khoảng cách.",
            "An AI camera and server track people and the AGV so OIA can issue proximity alerts."),
        "lab-tai-tao-3d-vr" => T("AI Vision hỗ trợ phân loại cấu kiện kiến trúc.",
            "AI Vision helps classify building components."),
        "lab-filmbot" => T("AI Vision phát hiện người qua webcam để theo dõi diễn viên được chọn.",
            "AI Vision detects people in a webcam feed to track the selected actor."),
        _ => T($"Hồ sơ ghi nhận {evidence}.", $"The project lists {Display(evidence)}.")
    };
}
