using System.ComponentModel.DataAnnotations;

namespace web_robotics.Models;

public sealed class MagazineIssue
{
    public int Id { get; set; }
    [MaxLength(200)] public string Name { get; set; } = "";
    public int Number { get; set; }
    [MaxLength(200)] public string Topic { get; set; } = "";
    [MaxLength(150)] public string Editor { get; set; } = "";
    [MaxLength(10000)] public string Introduction { get; set; } = "";
    public DateOnly ReleaseDate { get; set; }
    public bool IsPublished { get; set; }
    public Guid Version { get; set; }
    public List<MagazineEntry> Entries { get; set; } = [];
    public MagazineCover? Cover { get; set; }
}

public sealed class MagazineEntry
{
    public int MagazineIssueId { get; set; }
    public int ArticleId { get; set; }
    public int Position { get; set; }
}

public sealed class MagazineCover
{
    public int MagazineIssueId { get; set; }
    [MaxLength(20)] public string ContentType { get; set; } = "";
    public byte[] Bytes { get; set; } = [];
}

public sealed class MagazineEdit
{
    public int Id { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [Range(1, int.MaxValue)] public int Number { get; set; } = 1;
    [Required, StringLength(200)] public string Topic { get; set; } = "";
    [Required, StringLength(150)] public string Editor { get; set; } = "";
    [Required, StringLength(10000)] public string Introduction { get; set; } = "";
    [Required, DataType(DataType.Date)] public DateOnly? ReleaseDate { get; set; }
    public List<int> ArticleIds { get; set; } = [];
    public IFormFile? Cover { get; set; }
    public bool RemoveCover { get; set; }
    public bool HasCover { get; set; }
    public bool IsPublished { get; set; }
    public IReadOnlyList<MagazineArticleChoice> Choices { get; set; } = [];
}

public sealed record MagazineArticleChoice(int Id, string Title, string Category);

public sealed record MagazineReading(MagazineIssue Issue, IReadOnlyList<KnowledgeArticle> Articles,
    string? CoverUrl, bool IsPreview = false);
