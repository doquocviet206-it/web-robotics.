using Microsoft.EntityFrameworkCore;
using web_robotics.Models;

namespace web_robotics.Data;

public class RoboticsDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<ContentChange> Changes => Set<ContentChange>();
    public DbSet<LabMember> Members => Set<LabMember>();
    public DbSet<ProjectItem> Projects => Set<ProjectItem>();
    public IQueryable<ProjectItem> PublicProjects
    {
        get
        {
            var now = DateTime.UtcNow;
            return Projects.Where(p => !p.IsHidden && p.DeletedUtc == null && (p.PublishUtc == null || p.PublishUtc <= now));
        }
    }
    public DbSet<ProjectComment> ProjectComments => Set<ProjectComment>();
    public DbSet<ProjectDraft> ProjectDrafts => Set<ProjectDraft>();
    public DbSet<ResearchPublication> Publications => Set<ResearchPublication>();
    public DbSet<KnowledgeArticle> Articles => Set<KnowledgeArticle>();
    public DbSet<ArticleComment> ArticleComments => Set<ArticleComment>();
    public DbSet<MagazineIssue> MagazineIssues => Set<MagazineIssue>();
    public DbSet<MagazineEntry> MagazineEntries => Set<MagazineEntry>();
    public DbSet<MagazineCover> MagazineCovers => Set<MagazineCover>();
    public DbSet<LabDocGuide> Documents => Set<LabDocGuide>();
    public DbSet<DatabaseSeedState> SeedHistory => Set<DatabaseSeedState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectItem>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<ProjectItem>().Property(x => x.DeletedUtc).IsConcurrencyToken();
        modelBuilder.Entity<ProjectItem>().Property(x => x.IsHidden).IsConcurrencyToken();
        modelBuilder.Entity<ProjectItem>().Property(x => x.IsPinned).IsConcurrencyToken();
        modelBuilder.Entity<ProjectItem>().Property(x => x.PublishUtc).IsConcurrencyToken();
        modelBuilder.Entity<ProjectItem>().Property(x => x.ContentVersion).IsConcurrencyToken();
        modelBuilder.Entity<ProjectDraft>().HasOne<ProjectItem>().WithOne()
            .HasForeignKey<ProjectDraft>(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ProjectDraft>().Property(x => x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<ProjectComment>().HasOne<ProjectItem>().WithMany()
            .HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ProjectComment>().HasOne<ProjectComment>().WithMany()
            .HasForeignKey(x => x.ParentCommentId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ProjectComment>().HasIndex(x => new { x.ProjectId, x.CreatedAtUtc });
        modelBuilder.Entity<ProjectComment>().HasIndex(x => x.ParentCommentId);
        modelBuilder.Entity<KnowledgeArticle>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<MagazineIssue>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<MagazineIssue>().HasIndex(x => new { x.IsPublished, x.ReleaseDate });
        modelBuilder.Entity<MagazineEntry>().HasKey(x => new { x.MagazineIssueId, x.ArticleId });
        modelBuilder.Entity<MagazineEntry>().HasOne<KnowledgeArticle>().WithMany()
            .HasForeignKey(x => x.ArticleId);
        modelBuilder.Entity<MagazineCover>().HasKey(x => x.MagazineIssueId);
        modelBuilder.Entity<MagazineIssue>().HasOne(x => x.Cover).WithOne()
            .HasForeignKey<MagazineCover>(x => x.MagazineIssueId);
        modelBuilder.Entity<KnowledgeArticle>().HasQueryFilter(x => x.ReviewStatus == ArticleReviewStatus.Published);
        modelBuilder.Entity<KnowledgeArticle>().HasIndex(x => new { x.ReviewStatus, x.Id });
        modelBuilder.Entity<KnowledgeArticle>().HasIndex(x => new { x.SubmittedById, x.Id });
        modelBuilder.Entity<ArticleComment>().HasOne<KnowledgeArticle>().WithMany()
            .HasForeignKey(x => x.ArticleId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ArticleComment>().HasOne<ArticleComment>().WithMany()
            .HasForeignKey(x => x.ParentCommentId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ArticleComment>().HasIndex(x => new { x.ArticleId, x.CreatedAtUtc });
        modelBuilder.Entity<ResearchPublication>().HasIndex(x => x.Year);
        modelBuilder.Entity<ProjectItem>().HasIndex(x => x.Category);
        modelBuilder.Entity<KnowledgeArticle>().HasIndex(x => x.Category);
        modelBuilder.Entity<LabDocGuide>().HasIndex(x => x.Category);
    }
}

public class DatabaseSeedState
{
    public int Id { get; set; }
}
