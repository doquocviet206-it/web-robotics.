using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;

namespace web_robotics.Controllers;

[Authorize(Roles = AdminAccount.Administrator)]
[Route("quan-tri-noi-bo/tai-khoan")]
public sealed class AdminAccountsController(AdminAccountDbContext db, IPasswordHasher<AdminAccount> hasher) : Controller
{
    private IQueryable<AdminAccount> StaffAccounts => db.Accounts.Where(a =>
        a.Role == AdminAccount.Administrator || a.Role == AdminAccount.Editor);

    [HttpGet("")]
    public async Task<IActionResult> Index() =>
        View(await StaffAccounts.AsNoTracking().OrderBy(x => x.Username)
            .Select(x => new AccountRow(x.Id, x.Username, x.Role, x.JobTitle, x.Enabled, x.ContentPermissions, x.ManagingAdminId))
            .ToListAsync(HttpContext.RequestAborted));

    [HttpPost("them")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? username, string? password, string? role, string? jobTitle, [Bind(Prefix = "access")] Dictionary<string, ContentAccess>? access)
    {
        username = username?.Trim();
        jobTitle = (jobTitle ?? "").Trim();
        if (jobTitle.Length > 100) jobTitle = jobTitle[..100];
        if (username is not { Length: > 0 and <= 80 } || password is not { Length: >= 6 and <= 128 } || !ValidRole(role))
            return Back("Hãy nhập tên đăng nhập tối đa 80 ký tự, mật khẩu 6–128 ký tự và chọn vai trò.");

        if (!ModelState.IsValid || !TryGetPermissions(role, access, out var permissions))
            return Back("Hãy chọn mức quyền hợp lệ cho từng nhóm nội dung.");

        var account = new AdminAccount
        {
            ManagingAdminId = role == AdminAccount.Administrator ? CurrentAdminId : null,
            Username = username,
            NormalizedUsername = AdminAccount.Normalize(username),
            Role = role!,
            JobTitle = jobTitle,
            ContentPermissions = AdminAccess.ForRole(role!, permissions)
        };
        var cancellation = HttpContext.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (await db.Accounts.AnyAsync(x => x.NormalizedUsername == account.NormalizedUsername, cancellation))
            return Back("Tên đăng nhập đã được sử dụng.");

        account.PasswordHash = hasher.HashPassword(account, password);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Back("Đã tạo tài khoản.", success: true);
    }

    private IQueryable<AdminAccount> UserAccounts => db.Accounts.Where(a => a.Role == AdminAccount.User);

    [HttpGet("/quan-ly-nguoi-dung")]
    public async Task<IActionResult> Users() =>
        View(await UserAccounts.AsNoTracking().OrderByDescending(a => a.PasswordResetRequested).ThenBy(a => a.Username)
            .Select(a => new UserRow(a.Id, a.Username, a.Enabled, a.PasswordResetRequested, a.GoogleSubject != null))
            .ToListAsync(HttpContext.RequestAborted));

    [HttpGet("/quan-ly-nguoi-dung/{id:int}/chinh-sua")]
    public async Task<IActionResult> EditUser(int id)
    {
        var cancellation = HttpContext.RequestAborted;
        var account = await UserAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancellation);
        if (account is not { GoogleSubject: null })
            return NotFound();

        ViewBag.Profile = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(p => p.AccountId == id, cancellation);
        return View(new UserRow(account.Id, account.Username, account.Enabled, account.PasswordResetRequested, false));
    }

    [HttpPost("/quan-ly-nguoi-dung/{id:int}/chinh-sua")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(int id, string? username, string? role, string? newPassword, string? confirmPassword, bool verifiedOwner)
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

        if (newPassword != null || confirmPassword != null)
        {
            if (newPassword is not { Length: >= 6 and <= 128 } || newPassword != confirmPassword)
                return Invalid("Mật khẩu mới phải có 6–128 ký tự và khớp với ô xác nhận.");
            if (!verifiedOwner)
                return Invalid("Hãy xác minh chủ tài khoản trước khi cấp lại mật khẩu.");
        }

        var cancellation = HttpContext.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var account = await UserAccounts.SingleOrDefaultAsync(a => a.Id == id, cancellation);
        if (account is not { GoogleSubject: null })
            return NotFound();
        if (role == AdminAccount.Administrator && (!account.Enabled || account.PasswordResetRequested || newPassword != null))
            return Invalid("Để cấp quyền Admin, tài khoản phải hoạt động và đã xử lý xong yêu cầu cấp lại mật khẩu. Hãy đổi mật khẩu và cấp quyền trong hai lần lưu riêng.");

        account.Username = username!;
        account.NormalizedUsername = AdminAccount.Normalize(username!);
        if (role == AdminAccount.Administrator)
        {
            account.Role = AdminAccount.Administrator;
            account.ManagingAdminId = CurrentAdminId;
            account.ContentPermissions = AdminAccess.All;
        }
        if (newPassword != null)
        {
            account.PasswordHash = hasher.HashPassword(account, newPassword);
            account.PasswordVersion++;
            account.PasswordResetRequested = false;
        }

        try
        {
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            return Invalid("Tên đăng nhập đã được sử dụng.");
        }

        return UserResult(1, role == AdminAccount.Administrator
            ? "Đã cấp quyền Admin. Tài khoản đã được chuyển sang danh sách nhân sự."
            : newPassword != null ? "Đã cấp mật khẩu mới và thu hồi các phiên đăng nhập cũ." : "Đã cập nhật tài khoản.");
    }

    [HttpPost("/quan-ly-nguoi-dung/trang-thai")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetUserStatus(int id, bool enabled)
    {
        var changed = await UserAccounts.Where(a => a.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Enabled, enabled), HttpContext.RequestAborted);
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
        return RedirectToAction(nameof(Users));
    }

    [HttpPost("cap-nhat")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, string? role, string? jobTitle, bool enabled, [Bind(Prefix = "access")] Dictionary<string, ContentAccess>? access)
    {
        if (!ModelState.IsValid || !ValidRole(role) || !TryGetPermissions(role, access, out var permissions))
            return Back("Vai trò hoặc trạng thái không hợp lệ.");
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString())
            return Back("Hãy dùng một tài khoản Admin khác để thay đổi quyền của tài khoản đang đăng nhập.");

        jobTitle = (jobTitle ?? "").Trim();
        if (jobTitle.Length > 100) jobTitle = jobTitle[..100];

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
        account.Role = role!;
        account.JobTitle = jobTitle;
        account.Enabled = enabled;
        account.ContentPermissions = AdminAccess.ForRole(role!, permissions);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Back("Đã cập nhật quyền tài khoản.", success: true);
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
        return RedirectToAction(nameof(Index));
    }

    public sealed record AccountRow(int Id, string Username, string Role, string JobTitle, bool Enabled, int Permissions, int? ManagingAdminId);
    public sealed record UserRow(int Id, string Username, bool Enabled, bool PasswordResetRequested, bool UsesGoogle);
}
