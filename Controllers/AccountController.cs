using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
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

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpGet("doi-mat-khau")]
    public IActionResult ChangePassword()
    {
        return View();
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpPost("doi-mat-khau")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string? currentPassword, string? newPassword, string? confirmPassword)
    {
        if (string.IsNullOrEmpty(currentPassword) || newPassword is not { Length: >= 12 and <= 128 })
        {
            ViewBag.Error = "Mật khẩu mới phải dài từ 12 đến 128 ký tự.";
            return View();
        }

        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
        {
            ViewBag.Error = "Xác nhận mật khẩu mới chưa khớp.";
            return View();
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
        {
            return RedirectToAction(nameof(Login));
        }

        var cancellation = HttpContext.RequestAborted;
        var account = await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellation);
        if (account is not { Enabled: true })
        {
            return RedirectToAction(nameof(Login));
        }

        if (hasher.VerifyHashedPassword(account, account.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
        {
            ViewBag.Error = "Mật khẩu hiện tại chưa đúng.";
            return View();
        }

        account.PasswordHash = hasher.HashPassword(account, newPassword);
        await db.SaveChangesAsync(cancellation);
        ViewBag.Success = "Đã đổi mật khẩu thành công.";
        return View();
    }
}
