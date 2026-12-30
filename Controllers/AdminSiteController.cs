using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web_robotics.Data;
using web_robotics.Services;

namespace web_robotics.Controllers;

[Authorize(Roles = AdminAccount.Administrator)]
[Route("quan-tri-noi-bo/giao-dien")]
public sealed partial class AdminSiteController(SiteSettingsService settingsService, RoboticsDbContext db) : Controller
{
    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColorRegex();

    [HttpGet("")]
    public IActionResult Index() => View(settingsService.GetSettings());

    [HttpPost("luu")]
    [ValidateAntiForgeryToken]
    public IActionResult Save(SiteThemeSettings model)
    {
        var next = new SiteThemeSettings
        {
            SiteName = string.IsNullOrWhiteSpace(model.SiteName) ? "RoboLab" : model.SiteName.Trim()[..Math.Min(40, model.SiteName.Trim().Length)],
            AccentColor = CleanHex(model.AccentColor),
            DarkBackgroundColor = CleanHex(model.DarkBackgroundColor),
            DarkCardColor = CleanHex(model.DarkCardColor),
            LightBackgroundColor = CleanHex(model.LightBackgroundColor),
            HeroTitle = (model.HeroTitle ?? "").Trim(),
            HeroSubtitle = (model.HeroSubtitle ?? "").Trim()
        };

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
}
