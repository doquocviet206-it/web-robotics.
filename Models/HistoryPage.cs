using System.Text.Json;
using web_robotics.Data;

namespace web_robotics.Models;

public record HistoryRow(long Id, DateTime CreatedUtc, string Kind, string Target, string Actor, string Operation);

public record HistoryPage(List<HistoryRow> Rows, ContentChange? Selected, int Total, int Page, int Pages,
    string? Q, string? Kind, string? Operation, List<string> Kinds, List<string> Operations)
{
    private static Dictionary<string, JsonElement> Read(string? json)
    {
        if (json == null) return [];
        var fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;
        // Draft content is itself a serialized project. Compare its fields individually.
        if (fields.ContainsKey("Revision") && fields.TryGetValue("Content", out var content)
            && content.ValueKind == JsonValueKind.String)
        {
            try
            {
                var project = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(content.GetString()!);
                if (project != null)
                {
                    fields.Remove("Content");
                    foreach (var (key, value) in project)
                        fields.TryAdd(key, value);
                }
            }
            catch (JsonException) { /* Keep the original text for older drafts. */ }
        }
        return fields;
    }

    public IEnumerable<(string Label, string Before, string After, bool Changed)> Fields()
    {
        var before = Read(Selected?.BeforeJson);
        var after = Read(Selected?.AfterJson);
        foreach (var key in before.Keys.Union(after.Keys))
        {
            var a = before.GetValueOrDefault(key);
            var b = after.GetValueOrDefault(key);
            yield return (Label(key), Display(a, key), Display(b, key), a.ValueKind != b.ValueKind || !JsonElement.DeepEquals(a, b));
        }
    }

    private static string Display(JsonElement value, string key) => value.ValueKind switch
    {
        JsonValueKind.Undefined => "—",
        JsonValueKind.Null => "Chưa đặt",
        JsonValueKind.True => "Có",
        JsonValueKind.False => "Không",
        JsonValueKind.String when key == "Bytes" => $"Ảnh bìa ({value.GetBytesFromBase64().Length:N0} byte)",
        JsonValueKind.String when key == "ReviewStatus" => value.GetString() switch
        {
            "Published" => "Đã xuất bản", "Pending" => "Chờ duyệt", "Rejected" => "Đã từ chối", _ => value.ToString()
        },
        JsonValueKind.String when value.GetString() == "" => "(Trống)",
        JsonValueKind.Array => string.Join(", ", value.EnumerateArray().Select(x => x.ToString())),
        _ => value.ToString()
    };

    private static string Label(string key) => key switch
    {
        "Title" => "Tiêu đề", "Name" => "Tên", "Category" => "Danh mục", "Id" => "Mã",
        "ContentMarkdown" or "Content" or "Body" => "Nội dung", "Summary" => "Tóm tắt",
        "Description" => "Mô tả", "Tags" => "Thẻ", "Author" or "AuthorName" => "Tác giả",
        "PublishedDate" => "Ngày xuất bản", "ReviewStatus" => "Trạng thái duyệt",
        "Status" => "Trạng thái", "KeyFeatures" => "Tính năng", "Bytes" => "Ảnh bìa",
        "Level" => "Trình độ", "ReadTimeMinutes" => "Thời gian đọc (phút)", "Slug" => "Đường dẫn",
        "ProjectId" => "Mã dự án", "ArticleId" => "Mã bài viết", "Year" => "Năm",
        "ShortDescription" => "Mô tả ngắn", "DetailedDescription" => "Mô tả chi tiết",
        "TechStack" => "Công nghệ", "Specifications" => "Thông số kỹ thuật", "LeadResearcher" => "Chủ nhiệm",
        "ImageUrl" => "Đường dẫn ảnh", "ImageCaption" => "Chú thích ảnh", "ImageContent" => "Nội dung ảnh",
        "IsPinned" => "Ghim trang chủ", "IsHidden" => "Ẩn dự án", "DeletedUtc" => "Đưa vào thùng rác (UTC)",
        "Progress" => "Tiến độ (%)", "ResearchTeam" => "Thành viên nghiên cứu", "ViewCount" => "Lượt xem",
        "PublishUtc" => "Lịch công khai (UTC)", "ContentVersion" => "Phiên bản nội dung",
        "IsCompletedProduct" => "Sản phẩm hoàn thành", "Revision" => "Lần sửa", "UpdatedUtc" => "Cập nhật (UTC)",
        "SubmittedById" => "Mã người gửi", "Authors" => "Các tác giả", "Abstract" => "Tóm tắt",
        "JournalOrConference" => "Tạp chí hoặc hội nghị", "PaperUrl" => "Liên kết công bố",
        "CitationRank" => "Xếp hạng", "FileSize" => "Dung lượng", "Version" => "Phiên bản",
        "TargetAudience" => "Đối tượng đọc", "DownloadOrViewUrl" => "Liên kết tài liệu",
        "MagazineIssueId" => "Mã số tạp chí", "Position" => "Vị trí", "Number" => "Số",
        "Topic" => "Chủ đề", "Editor" => "Biên tập", "Introduction" => "Giới thiệu",
        "ReleaseDate" => "Ngày phát hành", "IsPublished" => "Đã xuất bản", "ContentType" => "Định dạng",
        "SiteName" => "Tên website", "SiteTagline" => "Khẩu hiệu", "AccentColor" => "Màu nhấn",
        "DarkBackgroundColor" => "Màu nền tối", "DarkCardColor" => "Màu thẻ tối",
        "LightBackgroundColor" => "Màu nền sáng", "BackgroundImageUrl" => "Ảnh nền",
        "BackgroundOverlayOpacity" => "Độ mờ lớp phủ", "HeroTitle" => "Tiêu đề chính", "HeroSubtitle" => "Tiêu đề phụ",
        "AuthorAccountId" => "Mã tác giả", "AuthorRole" => "Vai trò tác giả", "CreatedAtUtc" => "Ngày tạo (UTC)",
        "ParentCommentId" => "Mã bình luận gốc",
        _ => key
    };
}
