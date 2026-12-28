using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web_robotics.Data;
using web_robotics.Services;

namespace web_robotics.Controllers;

[Authorize(Roles = AdminAccount.Administrator)]
[Route("quan-tri-noi-bo/giao-dien")]
public sealed partial class AdminSiteController(SiteSettingsService settingsService, RoboticsDbContext db, IWebHostEnvironment environment) : Controller
{
    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColorRegex();

    [HttpGet("")]
    public IActionResult Index() => View(settingsService.GetSettings());

    [HttpPost("luu")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(SiteThemeSettings model, IFormFile? bgFile)
    {
        var current = settingsService.GetSettings();
        var next = new SiteThemeSettings
        {
            SiteName = string.IsNullOrWhiteSpace(model.SiteName) ? "RoboLab" : model.SiteName.Trim()[..Math.Min(40, model.SiteName.Trim().Length)],
            SiteTagline = string.IsNullOrWhiteSpace(model.SiteTagline) ? "PHÒNG THÍ NGHIỆM" : model.SiteTagline.Trim()[..Math.Min(50, model.SiteTagline.Trim().Length)],
            AccentColor = CleanHex(model.AccentColor),
            DarkBackgroundColor = CleanHex(model.DarkBackgroundColor),
            DarkCardColor = CleanHex(model.DarkCardColor),
            LightBackgroundColor = CleanHex(model.LightBackgroundColor),
            BackgroundImageUrl = CleanImageUrl(model.BackgroundImageUrl),
            BackgroundOverlayOpacity = Math.Clamp(model.BackgroundOverlayOpacity, 0.2, 0.98),
            HeroTitle = (model.HeroTitle ?? "").Trim(),
            HeroSubtitle = (model.HeroSubtitle ?? "").Trim()
        };

        if (bgFile is { Length: > 0 and <= 5 * 1024 * 1024 })
        {
            var ext = Path.GetExtension(bgFile.FileName);
            if (ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".JPG" or ".JPEG" or ".PNG" or ".WEBP")
            {
                var dir = Path.Combine(environment.WebRootPath, "uploads", "site");
                Directory.CreateDirectory(dir);
                var name = $"bg-{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
                await using var stream = System.IO.File.Create(Path.Combine(dir, name));
                await bgFile.CopyToAsync(stream, HttpContext.RequestAborted);
                next.BackgroundImageUrl = $"/uploads/site/{name}";
            }
        }
        else if (string.IsNullOrEmpty(next.BackgroundImageUrl) && !string.IsNullOrEmpty(model.BackgroundImageUrl))
        {
            next.BackgroundImageUrl = current.BackgroundImageUrl;
        }

        settingsService.SaveSettings(next, db, ContentChange.Author(User));
        TempData["Success"] = "Đã lưu cấu hình giao diện toàn trang.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("mac-dinh")]
    [ValidateAntiForgeryToken]
    public IActionResult Reset()
    {
        settingsService.SaveSettings(new(), db, ContentChange.Author(User), reset: true);
        TempData["Success"] = "Đã khôi phục giao diện mặc định.";
        return RedirectToAction(nameof(Index));
    }

    private static string CleanHex(string? value)
    {
        var trimmed = value?.Trim() ?? "";
        return HexColorRegex().IsMatch(trimmed) ? trimmed : "";
    }

    private static string CleanImageUrl(string? value)
    {
        var trimmed = value?.Trim() ?? "";
        if (string.IsNullOrEmpty(trimmed)) return "";
        if (trimmed.StartsWith('/') && !trimmed.StartsWith("//") && !trimmed.Contains('\\')) return trimmed;
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https") return trimmed;
        return "";
    }
}
