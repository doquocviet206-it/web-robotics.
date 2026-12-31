using System.Text;
using System.Text.RegularExpressions;

namespace web_robotics.Services;

public partial class RoboticsChatKnowledge
{
    private static readonly Regex QuestionWord = new(@"[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd}]*", RegexOptions.NonBacktracking);
    private static readonly Regex Courtesy = new(
        @"^(?:(?:ban|anh|chi|ad|bot) oi |(?:(?:cho )?minh (?:xin |muon )?|xin )?hoi (?:ve )?|vui long )+" +
        @"|(?: (?:nhe+|nha+|nhi|a|voi|di|giup minh|duoc khong))+$",
        RegexOptions.NonBacktracking);
    private static readonly Regex Recipient = new(@"\b(?:(?:ban|ad|bot) )?(?:gui (?:cho )?|cho )minh\b",
        RegexOptions.NonBacktracking);

    // Normalize the current question, choices and prior user turns identically.
    // Leave catalog titles, fixed replies and the original message to Gemini alone.
    private static string NormalizeQuestion(string message)
    {
        var text = Address.Replace(LabName.Replace(message.Normalize(NormalizationForm.FormC), "RoboLab"), "");
        text = Regex.Replace(text, @"\b([dđ])\.\s*a\b", "da", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\bRoboLab[’']s\b", "RoboLab", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\ba\.\s*i\b", "AI", RegexOptions.IgnoreCase);
        var tokens = QuestionWord.Matches(text);
        var words = tokens.Select(token => FoldText(token.Value)).ToArray();
        for (var i = 0; i < words.Length; i++)
        {
            var previous = i > 0 ? words[i - 1] : "";
            var next = i + 1 < words.Length ? words[i + 1] : "";
            var original = tokens[i].Value.ToLowerInvariant();
            if (IsSpeaker(original, previous, next))
            {
                words[i] = "minh";
                if (previous is "ho" or "gium" or "dum") words[i - 1] = "giup";
            }
            else words[i] = ExpandWord(words[i], original, previous, next);
        }
        var query = NormalizePhrases(string.Join(' ', words))
            .Replace("phong thi nghiem robotics", "robolab").Replace("phong thi nghiem", "phong lab");
        // "Gửi cho t bài viết" requests a link. "Gửi bài viết" is a submission.
        query = Courtesy.Replace(Recipient.Replace(query, "cho minh"), "");
        // In "view the site in English" the language is the control being asked about.
        if (!Has(query, "view the site", "view the website", "view this site", "view this website",
            "read the site", "read the website", "xem trang web", "xem web", "xem website"))
            query = Regex.Replace(query, @"\b(?:in english|bang tieng anh|in vietnamese|bang tieng viet)$", "").Trim();
        query = Regex.Replace(query, @"\b(?:who(?: s| is)? (?:leads?|runs|heads|manages|is leading|is responsible for|in charge of|responsible for)|(?:project |team )?lead(?:er)?|who is the (?:project )?lead)\b", "phu trach");
        query = Regex.Replace(query, @"\b(?:tech stack|technologies|technology stack|tech)\b", "cong nghe");
        query = Regex.Replace(query, @"\b(?:specifications?|specs?|hardware)\b", "thong so");
        query = Regex.Replace(query, @"\bin progress\b", "ongoing");
        query = Regex.Replace(query, @"\b(?:status|progress)\b", "tien do");
        if (Regex.IsMatch(query, @"^(?:(?:what|which) (?:are |is )?)?(?:(?:the|your|robolab|lab|main) )*research (?:areas|fields|topics)(?: (?:at|of) (?:robolab|the lab))?$"))
            return "research fields";
        query = Regex.Replace(query, @"\b(?:this|that) project\b", "du an nay");
        query = Regex.Replace(query, @"\b(?:first|second|third|fourth|last|[1234](?:st|nd|rd|th)) (?:one|project)\b", m => m.Value.Split(' ')[0]);
        query = Regex.Replace(query, @"\b(?:docs|documents) (?:of|for|about)\b", "tai lieu cua");
        query = Regex.Replace(query, @"\barticles (?:on|about|for)\b", "bai viet ve");
        query = Regex.Replace(query, @"\b(?:what s|whats)\b", "what is");
        query = Regex.Replace(query, @"^(?:how|what) about ", "con ");
        return query switch
        {
            "who" or "who s in charge" or "ai phu trach vay" => "phu trach",
            "what do you do" or "about robolab" or "what is the robotics lab" or "what is the robolab" => "what is robolab",
            "projects count" or "project count" or "number of projects" => "how many projects",
            "any ai" or "any ai here" => "ai projects",
            "contact info" or "contact information" or "how can i contact you" => "contact",
            "how can i join robolab" or "how do i join robolab" or "join robolab" => "tham gia robolab",
            "more" or "tell me more" or "details" => "chi tiet hon",
            "where can i find lab resources" or "resources" => "lab resources",
            "thank you" or "thx" => "thanks",
            _ => query
        };
    }

    private static bool IsSpeaker(string original, string previous, string next)
    {
        // Keep accents here: "tao" vs "tạo", "anh" vs "ảnh". At the start
        // of an unaccented question "tao du an" is still the verb "tạo".
        if (original is not ("tôi" or "toi" or "mình" or "minh" or "em" or "e" or "anh" or "a" or "chị" or "chi"
            or "t" or "tao" or "tui" or "tớ" or "to" or "tau" or "m" or "mik" or "mk")) return false;
        if (previous is "cho" or "gui" or "giup" or "ho" or "gium" or "dum") return true;
        return previous is ("" or "oi" or "de" or "vay" or "thi") &&
            next is ("muon" or "mun" or "can" or "hoi" or "xin" or "xem" or "coi" or "chon" or "tim"
                or "co" or "lam" or "phai" or "quen" or "dang" or "dk" or "dn");
    }

    private static string ExpandWord(string word, string original, string previous, string next)
    {
        // Short, ambiguous terms need a grammatical cue. Don't reinterpret
        // "đã", DC motors, a project identifier or "vs" in a comparison.
        var listSlot = previous is "" or "xem" or "muc" or "xin" or "minh" or "tim" or "cac" or "nhung" or "cua"
            or "vai" or "so" or "may" or "mot" or "bao nhieu" or "danh sach" or "sach" or "ke" or "ten"
            or "thieu" or "dang" or "them" or "tao" || int.TryParse(previous, out _);
        return word switch
        {
            "mun" => "muon",
            "coi" when original == "coi" => "xem",
            "bik" => "biet",
            "j" when previous is "la" or "co" or "lam" or "can" => "gi",
            "ntn" => "nhu the nao",
            "vs" when next == "" => "voi",
            "ms" when next == "nhat" => "moi",
            "may" when previous is ("xem" or "minh" or "xin") && next is ("bai" or "du" or "tai" or "san") => "vai",
            "r" when next == "" && previous is ("khai" or "thanh" or "xong") => "roi",
            "k" or "ko" or "hok" or "hk" or "hong" or "khum" when next == "" || previous is "duoc" or "co" => "khong",
            "dc" when original == "đc" || previous is "da" or "dang" ||
                previous is not ("co" or "nguon" or "dien") && next is ("ko" or "khong" or "k" or "hk") => "duoc",
            "bn" or "bnh" when next is "du" or "da" or "thanh" or "nguoi" or "tai" or "tl" or "bai" or "bv" or "sp" or "san" or "cong" => "bao nhieu",
            "ds" when listSlot => "danh sach",
            "kt" when listSlot => "kien thuc",
            "bv" when listSlot => "bai viet",
            "tl" when listSlot => "tai lieu",
            "sp" when listSlot => "san pham",
            "proj" or "projs" or "pj" or "pjs" => "projects",
            "sd" when original == "sd" && next is "ai" or "cong" or "ros" or "ros2" or "slam" => "su dung",
            "cn" when next == "ai" || previous == "dung" => "cong nghe",
            "da" when listSlot && original is "da" or "đa" &&
                next is not ("trien" or "duoc" or "dc" or "hoan" or "lam" or "thuc" or "dua") => "du an",
            "nckh" when previous == "bo" => "khoa hoc",
            "nckh" => "nghien cuu",
            "lh" when next is "voi" or "lab" or "robolab" or "chuyen" or "hop" or "" => "lien he",
            "dk" when next is "tk" or "tai" => "dang ky",
            "dk" when next == "" && previous != "" => "duoc khong",
            "dn" when next is "tk" or "tai" => "dang nhap",
            "tk" when previous is "dang ky" or "dang nhap" or "tao" or "ky" or "ki" or "nhap" => "tai khoan",
            "mk" when previous is "quen" or "lai" or "phuc" => "mat khau",
            "duan" => "du an",
            "tailieu" => "tai lieu",
            "baiviet" => "bai viet",
            "kienthuc" => "kien thuc",
            "nghiencuu" => "nghien cuu",
            "tapchi" => "tap chi",
            _ => word
        };
    }
}
