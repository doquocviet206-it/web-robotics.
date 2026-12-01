using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;

namespace web_robotics.Controllers;

[Route("quan-tri-noi-bo")]
public class AccountController(AdminAccountDbContext db, IPasswordHasher<AdminAccount> hasher) : Controller
{
    [HttpGet("dang-nhap")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true && (User.IsInRole(AdminAccount.Administrator) || User.IsInRole(AdminAccount.Editor)))
        {
            return RedirectToAction("Index", "Admin");
        }

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost("dang-nhap")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
    {
        var normalizedUsername = AdminAccount.Normalize(username ?? "");
        var account = await db.Accounts.SingleOrDefaultAsync(
            candidate => candidate.NormalizedUsername == normalizedUsername, HttpContext.RequestAborted);
        if (account is { Enabled: true } && password is { Length: <= 128 })
        {
            var result = hasher.VerifyHashedPassword(account, account.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
                return LoginFailed(returnUrl);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                account.PasswordHash = hasher.HashPassword(account, password);
                await db.SaveChangesAsync(HttpContext.RequestAborted);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new(ClaimTypes.Name, account.Username),
                new(ClaimTypes.Role, account.Role),
                new(AdminAccess.Claim, account.ContentPermissions.ToString())
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = true });

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Admin");
        }

        return LoginFailed(returnUrl);
    }

    private IActionResult LoginFailed(string? returnUrl)
    {
        ViewBag.Error = "Tên đăng nhập hoặc mật khẩu quản trị chưa đúng.";
        ViewBag.ReturnUrl = returnUrl;
        return View(nameof(Login));
    }

    [HttpPost("dang-xuat")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("tu-choi")]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
