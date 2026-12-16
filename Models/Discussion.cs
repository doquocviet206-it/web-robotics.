namespace web_robotics.Models;

public interface IDiscussionComment
{
    int Id { get; }
    int? ParentCommentId { get; }
    int AuthorAccountId { get; }
    string AuthorName { get; }
    string AuthorRole { get; }
    string Content { get; }
    DateTime CreatedAtUtc { get; }
}

public class ArticleComment : IDiscussionComment
{
    public int Id { get; set; }
    public int ArticleId { get; set; }
    public int? ParentCommentId { get; set; }
    public int AuthorAccountId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorRole { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public record Discussion(string Controller, string Slug, string Anchor, IReadOnlyList<IDiscussionComment> Comments);
