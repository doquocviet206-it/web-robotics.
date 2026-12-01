using System.Text.Json;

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

    public void SaveSettings(SiteThemeSettings settings)
    {
        lock (_sync)
        {
            _cached = settings;
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filePath, json);
        }
    }

    public void Reset() => SaveSettings(new SiteThemeSettings());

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
