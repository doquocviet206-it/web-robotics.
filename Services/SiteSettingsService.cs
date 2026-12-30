using System.Text.Json;
using web_robotics.Data;

namespace web_robotics.Services;

public sealed class SiteThemeSettings
{
    public const string DefaultHeroTitle = "Robotics Lab";
    public const string DefaultHeroSubtitle = "RoboLab nghiên cứu, thiết kế và thử nghiệm các hệ thống robot, trí tuệ nhân tạo và tự động hóa.";

    public string SiteName { get; set; } = "RoboLab";
    public string AccentColor { get; set; } = "";
    public string DarkBackgroundColor { get; set; } = "";
    public string DarkCardColor { get; set; } = "";
    public string LightBackgroundColor { get; set; } = "";
    public string HeroTitle { get; set; } = "";
    public string HeroSubtitle { get; set; } = "";
}

public sealed class SiteSettingsService
{
    private readonly string _filePath;
    private readonly object _sync = new();
    private SiteThemeSettings _cached;

    public SiteSettingsService(IWebHostEnvironment environment)
    {
        var dir = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "site-settings.json");
        _cached = LoadFromDisk();
    }

    public SiteThemeSettings GetSettings()
    {
        lock (_sync)
        {
            return new SiteThemeSettings
            {
                SiteName = _cached.SiteName,
                AccentColor = _cached.AccentColor,
                DarkBackgroundColor = _cached.DarkBackgroundColor,
                DarkCardColor = _cached.DarkCardColor,
                LightBackgroundColor = _cached.LightBackgroundColor,
                HeroTitle = _cached.HeroTitle,
                HeroSubtitle = _cached.HeroSubtitle
            };
        }
    }

    public void SaveSettings(SiteThemeSettings settings, RoboticsDbContext db, string actor, bool reset = false)
    {
        lock (_sync)
        {
            var before = JsonSerializer.Serialize(_cached);
            var after = JsonSerializer.Serialize(settings);
            if (before == after) return;
            using var transaction = db.Database.BeginTransaction();
            db.Changes.Add(new ContentChange
            {
                Actor = actor, Kind = "Giao diện", Target = "Cấu hình website",
                Operation = reset ? "Đặt lại" : "Chỉnh sửa", BeforeJson = before, AfterJson = after
            });
            db.SaveChanges();
            WriteSettings(after);
            try { transaction.Commit(); }
            catch
            {
                WriteSettings(before);
                throw;
            }
            _cached = settings;
        }
    }

    private void WriteSettings(string json)
    {
        var temp = _filePath + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, _filePath, overwrite: true);
    }

    private SiteThemeSettings LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_filePath)) return new SiteThemeSettings();
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<SiteThemeSettings>(json) ?? new SiteThemeSettings();
        }
        catch
        {
            return new SiteThemeSettings();
        }
    }
}
