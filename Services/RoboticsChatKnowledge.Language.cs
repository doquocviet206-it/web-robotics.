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
        return Courtesy.Replace(Recipient.Replace(query, "cho minh"), "");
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
            "da" when listSlot && original == "da" &&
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
