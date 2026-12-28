using System.Text.Json;
using web_robotics.Data;

namespace web_robotics.Services;

public sealed class SiteThemeSettings
{
    public string SiteName { get; set; } = "RoboLab";
    public string SiteTagline { get; set; } = "PHÒNG THÍ NGHIỆM";
    public string AccentColor { get; set; } = "";
    public string DarkBackgroundColor { get; set; } = "";
    public string DarkCardColor { get; set; } = "";
    public string LightBackgroundColor { get; set; } = "";
    public string BackgroundImageUrl { get; set; } = "";
    public double BackgroundOverlayOpacity { get; set; } = 0.86;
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
                SiteTagline = _cached.SiteTagline,
                AccentColor = _cached.AccentColor,
                DarkBackgroundColor = _cached.DarkBackgroundColor,
                DarkCardColor = _cached.DarkCardColor,
                LightBackgroundColor = _cached.LightBackgroundColor,
                BackgroundImageUrl = _cached.BackgroundImageUrl,
                BackgroundOverlayOpacity = _cached.BackgroundOverlayOpacity,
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
