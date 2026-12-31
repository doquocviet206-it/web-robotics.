using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;

namespace web_robotics.Data;

public partial class MySqlRoboticsDbContext(DbContextOptions<MySqlRoboticsDbContext> options,
    IHttpContextAccessor? http = null, Services.TranslationWarmup? warmup = null) : RoboticsDbContext(options)
{
    public DbSet<EnglishTranslation> EnglishTranslations => Set<EnglishTranslation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ContentChange>().ToTable("lich_su_noi_dung").HasIndex(x => x.CreatedUtc);
        modelBuilder.Entity<Models.KnowledgeArticle>().Property(x => x.ReviewStatus).IsConcurrencyToken();
        modelBuilder.Entity<Models.LabMember>().ToTable("thanh_vien");
        modelBuilder.Entity<Models.ProjectItem>().ToTable("du_an");
        modelBuilder.Entity<Models.ProjectComment>().ToTable("binh_luan_du_an");
        modelBuilder.Entity<Models.ProjectDraft>().ToTable("ban_nhap_du_an");
        modelBuilder.Entity<Models.ResearchPublication>().ToTable("cong_bo_khoa_hoc");
        modelBuilder.Entity<Models.KnowledgeArticle>().ToTable("bai_viet");
        modelBuilder.Entity<Models.ArticleComment>().ToTable("binh_luan_bai_viet");
        modelBuilder.Entity<Models.MagazineIssue>().ToTable("so_tap_chi");
        modelBuilder.Entity<Models.MagazineIssue>().Property(x => x.ReleaseDate)
            .HasConversion(date => date.ToDateTime(TimeOnly.MinValue), date => DateOnly.FromDateTime(date))
            .HasColumnType("date");
        modelBuilder.Entity<Models.MagazineEntry>().ToTable("bai_viet_trong_so");
        modelBuilder.Entity<Models.MagazineCover>().ToTable("anh_bia_tap_chi");
        modelBuilder.Entity<Models.LabDocGuide>().ToTable("tai_lieu");
        modelBuilder.Entity<DatabaseSeedState>().ToTable("lich_su_khoi_tao");
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties().Where(p => p.ClrType == typeof(string)))
                property.SetColumnType("longtext");
        }
        modelBuilder.Entity<Models.ProjectItem>().Property(x => x.Slug).HasColumnType("varchar(191)").HasMaxLength(191);
        modelBuilder.Entity<Models.KnowledgeArticle>().Property(x => x.Slug).HasColumnType("varchar(191)").HasMaxLength(191);
        modelBuilder.Entity<Models.ProjectItem>().Property(x => x.Category).HasColumnType("varchar(191)").HasMaxLength(191);
        modelBuilder.Entity<Models.KnowledgeArticle>().Property(x => x.Category).HasColumnType("varchar(191)").HasMaxLength(191);
        modelBuilder.Entity<Models.LabDocGuide>().Property(x => x.Category).HasColumnType("varchar(191)").HasMaxLength(191);
        var translations = modelBuilder.Entity<EnglishTranslation>();
        translations.ToTable("ban_dich_tieng_anh").HasKey(x => x.SourceHash);
        translations.Property(x => x.SourceHash).HasColumnType("char(64)").ValueGeneratedNever();
        translations.Property(x => x.Provider).HasColumnType("varchar(128)");
        AdminAccountDbContext.ConfigureAccounts(modelBuilder);
        ConfigureList(modelBuilder.Entity<Models.LabMember>().Property(x => x.Highlights));
        ConfigureList(modelBuilder.Entity<Models.ProjectItem>().Property(x => x.KeyFeatures));
        ConfigureList(modelBuilder.Entity<Models.KnowledgeArticle>().Property(x => x.Tags));
    }

    private static void ConfigureList(Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<List<string>> property)
    {
        property.HasConversion(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<List<string>>(value, (JsonSerializerOptions?)null) ?? new());
        property.HasColumnType("longtext");
        property.Metadata.SetValueComparer(new ValueComparer<List<string>>(
            (a, b) => a!.SequenceEqual(b!),
            value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            value => value.ToList()));
    }
}
