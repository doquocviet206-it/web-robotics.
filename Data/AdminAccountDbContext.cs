using Microsoft.EntityFrameworkCore;
using web_robotics.Models;

namespace web_robotics.Data;

public sealed class AdminAccount
{
    public const string Administrator = "Admin";
    public const string Editor = "Editor";
    public const string User = "User";
    public const string ContentRoles = Administrator + "," + Editor + "," + User;

    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string NormalizedUsername { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Editor;
    public int? ManagingAdminId { get; set; }
    public string JobTitle { get; set; } = "";
    public string? GoogleSubject { get; set; }
    public int ContentPermissions { get; set; } = AdminAccess.All;
    public bool Enabled { get; set; } = true;
    // Retained for the existing non-null column. Recovery no longer uses a manual approval flag.
    public bool PasswordResetRequested { get; set; }
    public int PasswordVersion { get; set; }

    public static string Normalize(string username) => username.Trim().ToUpperInvariant();
}

public sealed class AdminAccountDbContext(DbContextOptions<AdminAccountDbContext> options) : DbContext(options)
{
    public DbSet<AdminAccount> Accounts => Set<AdminAccount>();

    public DbSet<UserProfile> Profiles => Set<UserProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureAccounts(modelBuilder);
        modelBuilder.Entity<AdminAccount>().Property(a => a.PasswordVersion).IsConcurrencyToken();
    }

    internal static void ConfigureAccounts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminAccount>().ToTable("tai_khoan");
        modelBuilder.Entity<UserProfile>().ToTable("ho_so_nguoi_dung");
        modelBuilder.Entity<AdminAccount>().Property(x => x.NormalizedUsername).HasMaxLength(191);
        modelBuilder.Entity<AdminAccount>().Property(x => x.GoogleSubject).HasMaxLength(255);
        modelBuilder.Entity<UserProfile>().HasOne<AdminAccount>().WithOne().HasForeignKey<UserProfile>(p => p.AccountId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AdminAccount>().HasIndex(account => account.NormalizedUsername).IsUnique();
        modelBuilder.Entity<AdminAccount>().HasIndex(account => account.GoogleSubject).IsUnique();
    }
}
