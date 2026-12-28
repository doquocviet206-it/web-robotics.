using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using web_robotics.Services;
using web_robotics.Models;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;

namespace web_robotics.Controllers;

[Authorize(Roles = AdminAccount.Administrator)]
[Route("quan-tri-noi-bo/tai-khoan")]
public sealed class AdminAccountsController(AdminAccountDbContext db, AccountMail mail) : Controller
{
    private IQueryable<AdminAccount> StaffAccounts => db.Accounts.Where(a =>
        a.Role == AdminAccount.Administrator || a.Role == AdminAccount.Editor);

    [HttpGet("moi-nhan-su")]
    public IActionResult Invite() => View();

    [HttpGet("tra-cuu")]
    public async Task<IActionResult> Lookup(string? username)
    {
        username = username?.Trim();
        ViewBag.Query = username;
        if (username is not { Length: > 0 and <= 80 }) return View();
        var normalized = AdminAccount.Normalize(username);
        var account = await db.Accounts.AsNoTracking().Where(a => a.NormalizedUsername == normalized ||
                (a.GoogleSubject != null && a.Username == username))
            .OrderBy(a => a.Id)
            .Select(a => new AccountRow(a.Id, a.Username, a.Role, a.JobTitle, a.Enabled,
                a.ContentPermissions, a.ManagingAdminId, a.GoogleSubject != null))
            .FirstOrDefaultAsync(HttpContext.RequestAborted);
        return View(account);
    }

    [HttpPost("them")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? username, string? email, string? role, string? jobTitle, string? jobTitleOther, [Bind(Prefix = "access")] Dictionary<string, ContentAccess>? access)
    {
        username = username?.Trim();
        if (!ContentChoices.TryChoice(jobTitle, jobTitleOther, 100, false, out var resolvedJobTitle))
            return InvitationResult("Chọn chức vụ hoặc nhập chức vụ khác tối đa 100 ký tự.");
        email = AccountMail.ValidEmail(email);
        if (username is not { Length: > 0 and <= 80 } || username.Any(char.IsControl) || email == null || !ValidRole(role))
            return InvitationResult("Hãy nhập tên đăng nhập, email hợp lệ và chọn vai trò.");
        if (!mail.Configured)
            return InvitationResult("Chưa cấu hình dịch vụ email để gửi lời mời.");
        if (!ModelState.IsValid || !TryGetPermissions(role, access, out var permissions))
            return InvitationResult("Hãy chọn mức quyền hợp lệ cho từng nhóm nội dung.");

        var account = new AdminAccount
        {
            ManagingAdminId = role == AdminAccount.Administrator ? CurrentAdminId : null,
            Username = username,
            NormalizedUsername = AdminAccount.Normalize(username),
            Role = role!,
            JobTitle = resolvedJobTitle,
            ContentPermissions = AdminAccess.ForRole(role!, permissions)
        };
        var cancellation = HttpContext.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (await db.Accounts.AnyAsync(x => x.NormalizedUsername == account.NormalizedUsername, cancellation))
            return InvitationResult("Tên đăng nhập đã được sử dụng.");

        // No usable password until the recipient accepts the invitation.
        db.Accounts.Add(account);
        await db.SaveChangesAsync(cancellation);
        db.Profiles.Add(new UserProfile { AccountId = account.Id, ContactEmail = email });
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return mail.RequestLink(account.Username, email, invite: true)
            ? InvitationResult("Đã tạo tài khoản và xếp lịch gửi lời mời qua email.", success: true)
            : InvitationResult("Đã tạo tài khoản nhưng chưa gửi được thư. Người nhận có thể dùng Quên mật khẩu.");
    }

    private IQueryable<AdminAccount> UserAccounts => db.Accounts.Where(a => a.Role == AdminAccount.User);

    [HttpGet("/quan-ly-nguoi-dung/{id:int}/chinh-sua")]
    public async Task<IActionResult> EditUser(int id)
    {
        var cancellation = HttpContext.RequestAborted;
        var account = await UserAccounts.AsNoTracking().Where(a => a.Id == id && a.GoogleSubject == null)
            .Select(a => new UserRow(a.Id, a.Username, a.Enabled, false)).SingleOrDefaultAsync(cancellation);
        return account == null ? NotFound() : View(account);
    }

    [HttpPost("/quan-ly-nguoi-dung/{id:int}/chinh-sua")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(int id, string? username, string? role)
    {
        IActionResult Invalid(string message)
        {
            TempData["Error"] = message;
            return RedirectToAction(nameof(EditUser), new { id });
        }

        username = username?.Trim();
        if (!ModelState.IsValid || role is not (AdminAccount.User or AdminAccount.Administrator) ||
            !AccountController.IsValidUserName(username))
            return Invalid("Tên đăng nhập phải có 3–80 ký tự và chỉ gồm chữ cái không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.");

        var cancellation = HttpContext.RequestAborted;
        var target = UserAccounts.Where(a => a.Id == id && a.GoogleSubject == null);
        var normalized = AdminAccount.Normalize(username!);
        try
        {
            // Restrict the SQL update to the management fields. No credentials or contact information.
            int changed;
            if (role == AdminAccount.Administrator)
            {
                var manager = CurrentAdminId;
                changed = await target.Where(a => a.Enabled).ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Username, username!)
                    .SetProperty(a => a.NormalizedUsername, normalized)
                    .SetProperty(a => a.Role, AdminAccount.Administrator)
                    .SetProperty(a => a.ManagingAdminId, manager)
                    .SetProperty(a => a.ContentPermissions, AdminAccess.All)
                    .SetProperty(a => a.PasswordVersion, a => a.PasswordVersion + 1), cancellation);
            }
            else
            {
                changed = await target.ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Username, username!)
                    .SetProperty(a => a.NormalizedUsername, normalized), cancellation);
            }
            if (changed == 0) return Invalid("Không tìm thấy tài khoản phù hợp để cập nhật.");
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            return Invalid("Tên đăng nhập đã được sử dụng.");
        }

        return UserResult(1, role == AdminAccount.Administrator
            ? "Đã cấp quyền Admin cho tài khoản."
            : "Đã cập nhật tài khoản.");
    }

    [HttpPost("/quan-ly-nguoi-dung/trang-thai")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetUserStatus(int id, bool enabled)
    {
        var changed = await UserAccounts.Where(a => a.Id == id && a.Enabled != enabled)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Enabled, enabled)
                .SetProperty(a => a.PasswordVersion, a => a.PasswordVersion + 1), HttpContext.RequestAborted);
        return UserResult(changed, enabled ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.");
    }

    [HttpPost("/quan-ly-nguoi-dung/xoa")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var deleted = await UserAccounts.Where(a => a.Id == id).ExecuteDeleteAsync(HttpContext.RequestAborted);
        return UserResult(deleted, "Đã xóa tài khoản.");
    }

    private IActionResult UserResult(int affected, string message)
    {
        TempData[affected == 1 ? "Success" : "Error"] = affected == 1 ? message : "Không tìm thấy tài khoản người dùng.";
        return RedirectToAction(nameof(Lookup));
    }

    [HttpPost("cap-nhat")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, string? role, string? jobTitle, string? jobTitleOther, bool enabled, [Bind(Prefix = "access")] Dictionary<string, ContentAccess>? access)
    {
        if (!ModelState.IsValid || !ValidRole(role) || !TryGetPermissions(role, access, out var permissions))
            return Back("Vai trò hoặc trạng thái không hợp lệ.");
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString())
            return Back("Hãy dùng một tài khoản Admin khác để thay đổi quyền của tài khoản đang đăng nhập.");

        if (!ContentChoices.TryChoice(jobTitle, jobTitleOther, 100, false, out var resolvedJobTitle))
            return Back("Chọn chức vụ hoặc nhập chức vụ khác tối đa 100 ký tự.");

        var cancellation = HttpContext.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var account = await StaffAccounts.SingleOrDefaultAsync(x => x.Id == id, cancellation);
        if (account == null)
            return Back("Không tìm thấy tài khoản.");
        if (account.Role == AdminAccount.Administrator && account.ManagingAdminId != CurrentAdminId)
            return Back("Bạn chỉ có thể quản lý Admin trực tiếp dưới quyền.");

        if (account.Enabled && account.Role == AdminAccount.Administrator &&
            (!enabled || role != AdminAccount.Administrator) &&
            !await db.Accounts.AnyAsync(x => x.Id != id && x.Enabled && x.Role == AdminAccount.Administrator, cancellation))
            return Back("Cần giữ ít nhất một tài khoản Admin đang hoạt động.");

        if (account.Role == AdminAccount.Administrator && role != AdminAccount.Administrator)
        {
            await TransferSubordinates(id, cancellation);
            account.ManagingAdminId = null;
        }
        else if (account.Role != AdminAccount.Administrator && role == AdminAccount.Administrator)
            account.ManagingAdminId = CurrentAdminId;
        if (account.Role != role || account.Enabled != enabled) account.PasswordVersion++;
        account.Role = role!;
        account.JobTitle = resolvedJobTitle;
        account.Enabled = enabled;
        account.ContentPermissions = AdminAccess.ForRole(role!, permissions);
        try
        {
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return Back("Đã cập nhật quyền tài khoản.", success: true);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Back("Tài khoản vừa thay đổi. Hãy tải lại và thử lại.");
        }
    }

    [HttpPost("xoa")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var cancellation = HttpContext.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var deleted = await db.Accounts.Where(account => account.Id == id && account.Id != CurrentAdminId &&
            (account.Role == AdminAccount.Editor ||
             (account.Role == AdminAccount.Administrator && account.ManagingAdminId == CurrentAdminId)))
            .ExecuteDeleteAsync(cancellation);
        if (deleted == 0) return Back("Tài khoản không tồn tại hoặc bạn không có quyền xóa.");
        await TransferSubordinates(id, cancellation);
        await transaction.CommitAsync(cancellation);
        return Back("Đã xóa tài khoản.", success: true);
    }

    private int CurrentAdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private Task<int> TransferSubordinates(int id, CancellationToken cancellation) =>
        db.Accounts.Where(a => a.ManagingAdminId == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.ManagingAdminId, (int?)CurrentAdminId), cancellation);

    private static bool ValidRole(string? role) => role is AdminAccount.Administrator or AdminAccount.Editor;

    private static bool TryGetPermissions(string? role, Dictionary<string, ContentAccess>? access, out int permissions)
    {
        permissions = AdminAccess.All;
        return role == AdminAccount.Administrator || (access != null && AdminAccess.TryEncode(access, out permissions));
    }

    private IActionResult Back(string message, bool success = false)
    {
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Lookup));
    }

    private IActionResult InvitationResult(string message, bool success = false)
    {
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Invite));
    }

    public sealed record AccountRow(int Id, string Username, string Role, string JobTitle, bool Enabled, int Permissions, int? ManagingAdminId, bool UsesGoogle);
    public sealed record UserRow(int Id, string Username, bool Enabled, bool UsesGoogle);
}
