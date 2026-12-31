using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;
using System.Text.Json.Serialization;
using web_robotics.Models;

namespace web_robotics.Data;

public partial class MySqlRoboticsDbContext
{
    internal event Action? PublicCatalogChanged;

    private static readonly Dictionary<Type, string> Kinds = new()
    {
        [typeof(ProjectItem)] = "Dự án", [typeof(ProjectDraft)] = "Bản nháp dự án",
        [typeof(KnowledgeArticle)] = "Bài viết", [typeof(LabMember)] = "Thành viên",
        [typeof(ResearchPublication)] = "Công bố khoa học", [typeof(LabDocGuide)] = "Tài liệu",
        [typeof(ProjectComment)] = "Bình luận dự án", [typeof(ArticleComment)] = "Bình luận bài viết",
        [typeof(MagazineIssue)] = "Số tạp chí", [typeof(MagazineEntry)] = "Bài trong số",
        [typeof(MagazineCover)] = "Bìa tạp chí"
    };

    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    private static string Snapshot(PropertyValues values) =>
        JsonSerializer.Serialize(values.Properties.ToDictionary(p => p.Name, p => values[p]), Options);

    private static string Target(EntityEntry entry)
    {
        var key = string.Join("/", entry.Metadata.FindPrimaryKey()!.Properties.Select(p => entry.Property(p.Name).CurrentValue));
        var label = new[] { "Name", "Title", "AuthorName" }.FirstOrDefault(n => entry.Metadata.FindProperty(n) != null);
        return label == null ? $"#{key}" : $"{entry.Property(label).CurrentValue} · #{key}";
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        SaveWithHistory(false, acceptAllChangesOnSuccess, default).GetAwaiter().GetResult();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        SaveWithHistory(true, acceptAllChangesOnSuccess, cancellationToken);

    private async Task<int> SaveWithHistory(bool asynchronous, bool accept, CancellationToken ct)
    {
        var user = http?.HttpContext?.User;
        var pending = new List<(EntityEntry Entry, ContentChange Change)>();
        var catalogChanged = false;
        if (user != null || PublicCatalogChanged != null)
        {
            foreach (var entry in ChangeTracker.Entries())
            {
                if (!Kinds.TryGetValue(entry.Metadata.ClrType, out var kind) ||
                    entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

                // Include removals and visibility changes, even for imports outside an HTTP request.
                catalogChanged |= entry.Entity is ProjectItem or KnowledgeArticle or ResearchPublication
                    or LabDocGuide or MagazineIssue or MagazineEntry;
                if (user == null) continue;

                var operation = entry.State switch
                {
                    EntityState.Added => "Tạo mới",
                    EntityState.Deleted => "Xóa",
                    _ when entry.Entity is ProjectItem { RestoringVersion: true } => "Khôi phục phiên bản",
                    _ when entry.Entity is ProjectItem project && entry.Property(nameof(project.DeletedUtc)).IsModified
                        => project.DeletedUtc.HasValue ? "Chuyển vào thùng rác" : "Khôi phục",
                    _ when entry.Entity is ProjectItem { PublishUtc: not null } && entry.Property(nameof(ProjectItem.PublishUtc)).IsModified
                        => "Lên lịch công khai",
                    _ when entry.Entity is ProjectItem project && entry.Property(nameof(project.IsHidden)).IsModified
                        => project.IsHidden ? "Ẩn dự án" : "Công khai dự án",
                    _ when entry.Entity is ProjectItem project && entry.Property(nameof(project.IsPinned)).IsModified
                        => project.IsPinned ? "Ghim lên trang chủ" : "Bỏ ghim",
                    _ when entry.Entity is KnowledgeArticle article && entry.Property(nameof(article.ReviewStatus)).IsModified
                        => article.ReviewStatus switch
                        {
                            ArticleReviewStatus.Published => "Duyệt bài",
                            ArticleReviewStatus.Rejected => "Từ chối",
                            _ => "Gửi duyệt"
                        },
                    _ => "Chỉnh sửa"
                };
                pending.Add((entry, new ContentChange
                {
                    Actor = ContentChange.Author(user), Kind = kind, Operation = operation,
                    Target = Target(entry),
                    BeforeJson = entry.State == EntityState.Added ? null : Snapshot(entry.OriginalValues)
                }));
            }
        }

        if (pending.Count == 0)
        {
            var saved = asynchronous ? await base.SaveChangesAsync(accept, ct) : base.SaveChanges(accept);
            if (catalogChanged && saved > 0 && Database.CurrentTransaction == null) PublicCatalogChanged?.Invoke();
            return saved;
        }

        // Read generated keys after saving. Keep original states until both writes succeed.
        await using var transaction = Database.CurrentTransaction == null
            ? await Database.BeginTransactionAsync(ct) : null;
        var count = asynchronous ? await base.SaveChangesAsync(false, ct) : base.SaveChanges(false);
        foreach (var (entry, change) in pending)
        {
            if (entry.State != EntityState.Deleted)
            {
                change.Target = Target(entry);
                change.AfterJson = Snapshot(entry.CurrentValues);
            }
            if (change.BeforeJson == change.AfterJson) continue;
            await Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO lich_su_noi_dung (CreatedUtc, Actor, Kind, Target, Operation, BeforeJson, AfterJson)
                VALUES ({change.CreatedUtc}, {change.Actor}, {change.Kind}, {change.Target}, {change.Operation},
                        {change.BeforeJson}, {change.AfterJson})
                """, ct);
        }
        if (transaction != null)
        {
            await transaction.CommitAsync(ct);
            if (catalogChanged) PublicCatalogChanged?.Invoke();
        }
        if (transaction != null && warmup != null)
            foreach (var (entry, change) in pending)
                if (change.AfterJson != null && change.AfterJson != change.BeforeJson)
                    warmup.Published(entry.Entity);
        if (accept) ChangeTracker.AcceptAllChanges();
        return count;
    }
}
