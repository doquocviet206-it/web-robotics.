using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using MySql.Data.MySqlClient;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.RegularExpressions;

namespace web_robotics.Controllers;

[Route("tai-khoan")]
public class AccountController(AdminAccountDbContext db, IPasswordHasher<AdminAccount> hasher, IConfiguration configuration,
    AccountMail mail, PasswordResetLinks links) : Controller
{
    internal static bool IsValidUserName(string? username) =>
        username is { Length: >= 3 and <= 80 } &&
        username.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');

    private static string? NormalizePhone(string? value)
    {
        var raw = value?.Trim();
        if (raw is not { Length: > 0 and <= 254 }) return null;
        var phone = Regex.Replace(raw, @"[ ()-]", "");
        if (Regex.IsMatch(phone, "^0[1-9][0-9]{8}$")) phone = "+84" + phone[1..];
        return Regex.IsMatch(phone, @"^\+[1-9][0-9]{7,14}$") ? phone : null;
    }

    private string PublicHome => configuration["AdminPortal:PublicUrl"] ?? "http://localhost:5191";
    private string AdminPortalHome
    {
        get
        {
            if (Uri.TryCreate(configuration["AdminPortal:Url"], UriKind.Absolute, out var adminUri))
                return new Uri(adminUri, "/quan-tri-noi-bo").ToString();

            var publicUri = new Uri(PublicHome);
            return new UriBuilder(
                Uri.UriSchemeHttp,
                publicUri.Host,
                configuration.GetValue("AdminPortal:Port", 5192),
                "/quan-tri-noi-bo").Uri.ToString();
        }
    }

    [HttpGet("dang-nhap")]
    public IActionResult Login(string? returnUrl = null, bool googleError = false)
    {
        var adminPortal = HttpContext.Connection.LocalPort == configuration.GetValue("AdminPortal:Port", 5192);
        if (adminPortal && User.Identity?.IsAuthenticated == true && !User.IsInRole(AdminAccount.Administrator))
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        if (User.IsInRole(AdminAccount.Administrator) && !adminPortal)
            return Redirect(AdminPortalHome);

        if (User.Identity?.IsAuthenticated == true && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        if (User.IsInRole(AdminAccount.User))
            return Redirect(PublicHome);

        if (User.Identity?.IsAuthenticated == true && (User.IsInRole(AdminAccount.Administrator) || User.IsInRole(AdminAccount.Editor)))
        {
            return RedirectToAction("Index", "Admin");
        }

        ViewBag.ReturnUrl = returnUrl;
        if (googleError) ViewBag.Error = "Không thể đăng nhập bằng Google. Vui lòng thử lại hoặc liên hệ Admin.";
        return View();
    }

    [HttpPost("dang-nhap-google")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GoogleLogin(string? returnUrl,
        [FromServices] IAuthenticationSchemeProvider schemes)
    {
        if (await schemes.GetSchemeAsync(GoogleDefaults.AuthenticationScheme) == null)
            return RedirectToAction(nameof(Login), new { googleError = true });

        return Challenge(new AuthenticationProperties
        {
            RedirectUri = Url.IsLocalUrl(returnUrl) ? returnUrl : PublicHome
        }, GoogleDefaults.AuthenticationScheme);
    }

    [HttpPost("dang-nhap")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] string username, [FromForm] string password, string? returnUrl = null)
    {
        var normalizedUsername = AdminAccount.Normalize(username ?? "");
        var account = await db.Accounts.SingleOrDefaultAsync(
            candidate => candidate.NormalizedUsername == normalizedUsername, HttpContext.RequestAborted);
        var adminPortal = HttpContext.Connection.LocalPort == configuration.GetValue("AdminPortal:Port", 5192);
        if (account is { Enabled: true, GoogleSubject: null, PasswordHash.Length: > 0 } &&
            (!adminPortal || account.Role == AdminAccount.Administrator) && password is { Length: <= 128 })
        {
            var result = hasher.VerifyHashedPassword(account, account.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
                return LoginFailed(returnUrl);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                var hash = hasher.HashPassword(account, password);
                var updated = await db.Accounts.Where(a => a.Id == account.Id && a.PasswordHash == account.PasswordHash)
                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.PasswordHash, hash), HttpContext.RequestAborted);
                if (updated == 0) return LoginFailed(returnUrl);
            }

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                AdminAccess.CreatePrincipal(account),
                new AuthenticationProperties { IsPersistent = true });

            if (account.Role == AdminAccount.Administrator)
            {
                if (!adminPortal)
                    return Redirect(AdminPortalHome);

                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Admin");
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return account.Role == AdminAccount.User ? Redirect(PublicHome) : RedirectToAction("Index", "Admin");
        }

        return LoginFailed(returnUrl);
    }

    private IActionResult LoginFailed(string? returnUrl)
    {
        ViewBag.Error = "Tên đăng nhập hoặc mật khẩu chưa đúng.";
        ViewBag.ReturnUrl = returnUrl;
        return View(nameof(Login));
    }

    [HttpGet("quen-mat-khau")]
    public IActionResult ForgotPassword() => View();

    [HttpPost("quen-mat-khau")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("password-recovery")]
    public IActionResult ForgotPassword([FromForm] string? username, [FromForm] string? contact)
    {
        username = username?.Trim();
        var email = AccountMail.ValidEmail(contact);
        if (username is not { Length: > 0 and <= 80 } || email == null)
        {
            ViewBag.Error = "Hãy nhập tên đăng nhập và email hợp lệ.";
            return View();
        }
        if (!mail.RequestLink(username, email))
        {
            ViewBag.Error = "Dịch vụ email tạm thời chưa khả dụng. Vui lòng thử lại sau.";
            return View();
        }
        TempData["PasswordRequest"] = "Nếu thông tin khớp với tài khoản, bạn sẽ nhận được liên kết đặt lại mật khẩu qua email.";
        return RedirectToAction(nameof(ForgotPassword));
    }

    [HttpGet("dat-lai-mat-khau")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ResetPassword()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View();
    }

    // Opening a link only checks it. The update below must recheck it immediately before saving.
    [HttpPost("kiem-tra-lien-ket")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> CheckResetLink([FromForm] string? code)
    {
        var ticket = links.Read(code, out _);
        var valid = ticket != null && await ResetAccount(ticket).AnyAsync(HttpContext.RequestAborted);
        return Json(new { valid, otherAccount = valid && SignedInAsAnotherAccount(ticket!) });
    }

    private IQueryable<AdminAccount> ResetAccount(PasswordResetLinks.Ticket ticket) =>
        db.Accounts.AsNoTracking().Where(a => a.Id == ticket.AccountId && a.PasswordVersion == ticket.Version &&
            a.Enabled && a.GoogleSubject == null &&
            db.Profiles.Any(p => p.AccountId == a.Id && p.ContactEmail == ticket.Email));

    private bool SignedInAsAnotherAccount(PasswordResetLinks.Ticket ticket) =>
        User.Identity?.IsAuthenticated == true &&
        User.FindFirstValue(ClaimTypes.NameIdentifier) != ticket.AccountId.ToString();

    [HttpPost("dat-lai-mat-khau")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> ResetPassword([FromForm] string? code, [FromForm] string? newPassword,
        [FromForm] string? confirmPassword)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        IActionResult InvalidLink()
        {
            ViewBag.InvalidLink = true;
            return View();
        }

        var ticket = links.Read(code, out var expiry);
        if (ticket == null) return InvalidLink();
        if (SignedInAsAnotherAccount(ticket))
        {
            ViewBag.OtherAccount = true;
            return View();
        }

        var ct = HttpContext.RequestAborted;
        var account = await ResetAccount(ticket).SingleOrDefaultAsync(ct);
        if (account == null) return InvalidLink();

        if (newPassword is not { Length: >= 6 and <= 128 } || newPassword != confirmPassword)
        {
            ViewBag.Error = "Mật khẩu phải có 6–128 ký tự và khớp với ô xác nhận.";
            ViewBag.Code = code;
            return View();
        }
        if (!await ReplacePasswordAsync(account, newPassword, expiry, ct)) return InvalidLink();
        if (User.Identity?.IsAuthenticated == true)
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Đã đặt lại mật khẩu. Hãy đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("dang-ky")]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect(PublicHome);

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost("dang-ky")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register([FromForm] string? username, [FromForm] string? contact,
        [FromForm] string? password, [FromForm] string? confirmPassword, string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect(PublicHome);

        username = username?.Trim();
        ViewBag.Username = username;
        ViewBag.Contact = contact;
        ViewBag.ReturnUrl = returnUrl;
        if (!IsValidUserName(username))
        {
            ViewBag.Error = "Tên đăng nhập phải có 3–80 ký tự, gồm chữ cái không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.";
            return View();
        }
        if (password is not { Length: >= 6 and <= 128 } || password != confirmPassword)
        {
            ViewBag.Error = "Mật khẩu phải có 6–128 ký tự và khớp với ô xác nhận.";
            return View();
        }

        contact = AccountMail.ValidEmail(contact);
        if (contact == null)
        {
            ViewBag.Error = "Hãy nhập email hợp lệ.";
            return View();
        }
        var account = new AdminAccount
        {
            Username = username!,
            NormalizedUsername = AdminAccount.Normalize(username!),
            Role = AdminAccount.User,
            ContentPermissions = 0
        };
        account.PasswordHash = hasher.HashPassword(account, password);
        db.Accounts.Add(account);
        using var transaction = await db.Database.BeginTransactionAsync(HttpContext.RequestAborted);
        try
        {
            await db.SaveChangesAsync(HttpContext.RequestAborted);
            db.Profiles.Add(new UserProfile
            {
                AccountId = account.Id,
                ContactEmail = contact
            });
            await db.SaveChangesAsync(HttpContext.RequestAborted);
            await transaction.CommitAsync(HttpContext.RequestAborted);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            ViewBag.Error = "Tên đăng nhập đã được sử dụng.";
            return View();
        }

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, AdminAccess.CreatePrincipal(account));
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect(PublicHome);
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpGet("chia-se-kien-thuc")]
    public IActionResult ShareKnowledge()
    {
        if (User.CanWriteArticle())
        {
            var adminPort = configuration.GetValue("AdminPortal:Port", 5192);
            if (User.IsInRole(AdminAccount.Administrator) && HttpContext.Connection.LocalPort != adminPort)
                return Redirect(Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(
                    AdminPortalHome, new Dictionary<string, string?> { ["tab"] = "articles", ["edit"] = "0" }));

            return RedirectToAction("Index", "Admin", new { tab = "articles", edit = 0 });
        }

        return User.IsInRole(AdminAccount.User)
            ? RedirectToAction(nameof(UserHome))
            : Forbid();
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpGet("nguoi-dung")]
    public async Task<IActionResult> UserHome([FromServices] RoboticsDbContext content)
    {
        if (!User.IsInRole(AdminAccount.User))
        {
            if (User.IsInRole(AdminAccount.Administrator))
                return Redirect(AdminPortalHome);

            return RedirectToAction("Index", "Admin");
        }
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Forbid();

        var articles = await content.Articles.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.SubmittedById == userId).OrderByDescending(x => x.Id).Take(AdminIndexModel.PageSize)
            .Select(x => new ArticleReviewRow(x.Id, x.Title, x.Author, x.Category, x.Slug, x.ReviewStatus))
            .ToListAsync(HttpContext.RequestAborted);
        var profile = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(p => p.AccountId == userId, HttpContext.RequestAborted) ?? new UserProfile();
        profile.JobTitle = await db.Accounts.Where(a => a.Id == userId).Select(a => a.JobTitle).SingleAsync(HttpContext.RequestAborted);
        ViewBag.Profile = profile;
        return View(articles);
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpGet("ho-so/anh-dai-dien")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ProfileAvatar(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Forbid();
        var profile = await db.Profiles.AsNoTracking().Where(p => p.AccountId == id)
            .Select(p => new { p.Avatar, p.AvatarType }).SingleOrDefaultAsync(cancellationToken);
        if (profile?.Avatar is not { Length: > 0 } avatar || profile.AvatarType is not ("image/png" or "image/jpeg"))
            return NotFound();

        return File(avatar, profile.AvatarType);
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpGet("ho-so/chinh-sua")]
    public async Task<IActionResult> EditProfile()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Forbid();
        var profile = await db.Profiles.FindAsync(id) ?? new UserProfile();
        ViewBag.SavedEmail = profile.ContactEmail?.Trim() ?? "";
        ViewBag.SavedPhone = profile.Phone?.Trim() ?? "";
        profile.JobTitle = await db.Accounts.Where(a => a.Id == id).Select(a => a.JobTitle).SingleAsync();
        return View(profile);
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpPost("ho-so/chinh-sua")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public async Task<IActionResult> EditProfile([Bind("DisplayName,ContactEmail,Phone,JobTitle,Organization,Biography")] UserProfile input,
        IFormFile? avatarFile, [FromForm] string? currentPassword, bool removeAvatar, [FromForm] string? jobTitleOther)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Forbid();
        var ct = HttpContext.RequestAborted;
        var account = await db.Accounts.SingleAsync(a => a.Id == id, ct);
        var profile = await db.Profiles.FindAsync(id);
        input.Avatar = profile?.Avatar;
        input.AvatarType = profile?.AvatarType;
        if (!ContentChoices.TryChoice(input.JobTitle, jobTitleOther, 100, false, out var jobTitle))
            ModelState.AddModelError(nameof(input.JobTitle), "Chọn chức vụ hoặc nhập chức vụ khác tối đa 100 ký tự.");
        input.JobTitle = jobTitle;
        var email = string.IsNullOrWhiteSpace(input.ContactEmail) ? null : input.ContactEmail.Trim();
        var phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();
        var savedEmail = string.IsNullOrWhiteSpace(profile?.ContactEmail) ? null : profile.ContactEmail.Trim();
        var savedPhone = string.IsNullOrWhiteSpace(profile?.Phone) ? null : profile.Phone.Trim();
        var changedEmail = !string.Equals(email, savedEmail, StringComparison.Ordinal);
        var changedPhone = !string.Equals(phone, savedPhone, StringComparison.Ordinal);
        var changedContact = changedEmail || changedPhone;
        if (phone != null && NormalizePhone(phone) is null)
            ModelState.AddModelError(nameof(input.Phone), "Nhập số điện thoại Việt Nam hoặc số có mã quốc gia.");
        if ((email != null || savedEmail != null) && AccountMail.ValidEmail(email) == null)
            ModelState.AddModelError(nameof(input.ContactEmail), "Địa chỉ email chưa hợp lệ.");
        if (account.GoogleSubject == null)
        {
            if (changedContact)
            {
                if (string.IsNullOrEmpty(currentPassword))
                    ModelState.AddModelError(nameof(currentPassword), "Vui lòng nhập mật khẩu hiện tại.");
                else if (hasher.VerifyHashedPassword(account, account.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
                    ModelState.AddModelError(nameof(currentPassword), "Mật khẩu hiện tại chưa đúng.");
            }
        }
        else if (changedContact
            && (!long.TryParse(User.FindFirstValue("robolab:google-auth-time"), out var timestamp)
                || DateTimeOffset.UtcNow.ToUnixTimeSeconds() - timestamp > 300))
        {
            ModelState.AddModelError("", "Hãy xác thực lại bằng Google trước khi đổi thông tin liên hệ.");
        }
        if (avatarFile != null)
        {
            if (avatarFile.Length is > 0 and <= 2 * 1024 * 1024)
            {
                using var buffer = new MemoryStream();
                await avatarFile.CopyToAsync(buffer, ct);
                var bytes = buffer.ToArray();
                var type = bytes.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10}) ? "image/png"
                    : bytes.AsSpan().StartsWith(new byte[]{255,216,255}) ? "image/jpeg" : null;
                if (type != null) { input.Avatar = bytes; input.AvatarType = type; }
                else ModelState.AddModelError("", "Ảnh đại diện phải là tệp PNG hoặc JPEG.");
            }
            else ModelState.AddModelError("", "Ảnh đại diện tối đa 2 MB.");
        }
        else if (removeAvatar) { input.Avatar = null; input.AvatarType = null; }

        if (ModelState.IsValid)
        {
            if (profile == null) { profile = new UserProfile { AccountId = id }; db.Profiles.Add(profile); }
            profile.DisplayName = input.DisplayName?.Trim();
            var resetPasswordVersion = account.GoogleSubject == null && changedEmail;
            if (resetPasswordVersion) account.PasswordVersion++;
            profile.ContactEmail = email;
            profile.Phone = phone;
            profile.Organization = input.Organization?.Trim();
            profile.Biography = input.Biography?.Trim();
            profile.Avatar = input.Avatar;
            profile.AvatarType = input.AvatarType;
            account.JobTitle = jobTitle;
            try
            {
                await db.SaveChangesAsync(ct);
                if (resetPasswordVersion) await RefreshSessionAsync(account);
                TempData["Success"] = "Đã lưu thông tin hồ sơ.";
                return RedirectToAction(nameof(EditProfile));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Chưa lưu được hồ sơ. Vui lòng thử lại.");
            }
        }
        if (avatarFile != null || removeAvatar)
        {
            var saved = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(p => p.AccountId == id, ct);
            input.Avatar = saved?.Avatar;
            input.AvatarType = saved?.AvatarType;
        }
        ViewBag.SavedEmail = savedEmail ?? "";
        ViewBag.SavedPhone = savedPhone ?? "";
        return View(input);
    }
    [HttpPost("dang-xuat")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("tu-choi")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpGet("doi-mat-khau")]
    public IActionResult ChangePassword()
    {
        if (User.HasClaim(AdminAccess.LoginProviderClaim, "google")) return Forbid();
        return View();
    }

    [Authorize(Roles = AdminAccount.ContentRoles)]
    [HttpPost("doi-mat-khau")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([FromForm] string? currentPassword, [FromForm] string? newPassword, [FromForm] string? confirmPassword)
    {
        if (User.HasClaim(AdminAccess.LoginProviderClaim, "google")) return Forbid();
        if (string.IsNullOrEmpty(currentPassword) || newPassword is not { Length: >= 6 and <= 128 })
        {
            ViewBag.Error = "Mật khẩu mới phải dài từ 6 đến 128 ký tự.";
            return View();
        }

        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
        {
            ViewBag.Error = "Xác nhận mật khẩu mới chưa khớp.";
            ViewBag.ConfirmPasswordMismatch = true;
            return View();
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
        {
            return RedirectToAction(nameof(Login));
        }

        var cancellation = HttpContext.RequestAborted;
        var account = await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellation);
        if (account is not { Enabled: true, GoogleSubject: null })
        {
            return RedirectToAction(nameof(Login));
        }

        if (hasher.VerifyHashedPassword(account, account.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
        {
            ViewBag.Error = "Mật khẩu hiện tại chưa đúng.";
            return View();
        }

        if (!await ReplacePasswordAsync(account, newPassword, null, cancellation))
            return RedirectToAction(nameof(Login));
        await RefreshSessionAsync(account);
        ViewBag.Success = "Đã đổi mật khẩu thành công.";
        return View();
    }

    private async Task<bool> ReplacePasswordAsync(AdminAccount account, string password, DateTimeOffset? expiry, CancellationToken ct)
    {
        var hash = hasher.HashPassword(account, password);
        if (expiry <= DateTimeOffset.UtcNow) return false;

        // Optimistic concurrency makes both recovery and self-service changes single-use.
        var updated = await db.Accounts.Where(a => a.Id == account.Id && a.Enabled &&
                a.GoogleSubject == null && a.PasswordVersion == account.PasswordVersion)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.PasswordHash, hash)
                .SetProperty(a => a.PasswordVersion, a => a.PasswordVersion + 1), ct);
        if (updated != 1) return false;

        account.PasswordVersion++;
        mail.NotifyPasswordChange(account.Id);
        return true;
    }

    private async Task RefreshSessionAsync(AdminAccount account)
    {
        var session = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            AdminAccess.CreatePrincipal(account), session.Properties);
    }
}
