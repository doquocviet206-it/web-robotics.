using System.Net;
using System.Threading.Channels;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MimeKit;
using web_robotics.Data;

namespace web_robotics.Services;

// Keep SMTP and account lookup off the public request path. A request for an
// unknown account gets the same response as one for a registered address.
public sealed class AccountMail(
    IServiceScopeFactory scopes, PasswordResetLinks links, IConfiguration config,
    IWebHostEnvironment environment, IMemoryCache cache, ILogger<AccountMail> logger) : BackgroundService
{
    private sealed record Delivery(string? Username, string? Email, int? ChangedAccountId = null, bool Invite = false);
    private readonly Channel<Delivery> queue = Channel.CreateBounded<Delivery>(
        new BoundedChannelOptions(128) { SingleReader = true });

    private readonly string? host = config["Smtp:Host"]?.Trim();
    private readonly int port = config.GetValue("Smtp:Port", 587);
    private readonly string? sender = config["Smtp:From"]?.Trim();
    private readonly string? user = config["Smtp:Username"];
    private readonly string? password = config["Smtp:Password"];
    public string? ContactEmail { get; } = ValidEmail(config["LabContact:Email"]);
    private readonly Uri? publicUrl = Uri.TryCreate(config["AdminPortal:PublicUrl"] ?? "http://localhost:5191",
        UriKind.Absolute, out var uri) ? uri : null;

    public static string? ValidEmail(string? input)
    {
        var text = input?.Trim();
        return text is { Length: > 0 and <= 254 } && !text.Any(char.IsControl)
            && System.Net.Mail.MailAddress.TryCreate(text, out var address)
            && address.Address == text && address.Host.Contains('.') && MailboxAddress.TryParse(text, out _)
            ? text : null;
    }

    private bool SmtpConfigured => !string.IsNullOrWhiteSpace(host) && port is > 0 and <= 65535
        && ValidEmail(sender) != null && string.IsNullOrEmpty(user) == string.IsNullOrEmpty(password);

    public bool ContactConfigured => SmtpConfigured && ContactEmail != null;

    public bool Configured => SmtpConfigured && publicUrl is { UserInfo.Length: 0 } && (publicUrl.Scheme == Uri.UriSchemeHttps ||
            (environment.IsDevelopment() && publicUrl.IsLoopback && publicUrl.Scheme == Uri.UriSchemeHttp));

    public async Task<bool> SendContactAsync(string name, string replyEmail, string text, CancellationToken ct)
    {
        if (!ContactConfigured || ValidEmail(replyEmail) == null) return false;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            using var message = new MimeMessage();
            message.From.Add(new MailboxAddress("RoboLab", sender!));
            message.To.Add(MailboxAddress.Parse(ContactEmail!));
            message.ReplyTo.Add(MailboxAddress.Parse(replyEmail));
            message.Subject = "RoboLab · Liên hệ hợp tác";
            message.Body = new TextPart("plain") { Text = $"{name} ({replyEmail})\n\n{text}" };
            await SendAsync(message, Transport(), timeout.Token);
            return true;
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Contact email failed ({ErrorType}).", exception.GetType().Name);
            return false;
        }
    }

    public bool RequestLink(string username, string email, bool invite = false) =>
        Configured && queue.Writer.TryWrite(new(AdminAccount.Normalize(username), email, Invite: invite));

    public void NotifyPasswordChange(int accountId)
    {
        if (Configured && !queue.Writer.TryWrite(new(null, null, accountId)))
            logger.LogWarning("Password notification queue full.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Configured)
            logger.LogWarning("Account email unavailable. Check Smtp settings and AdminPortal:PublicUrl.");
        await foreach (var request in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                await DeliverAsync(request, timeout.Token);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                // SMTP exceptions can contain the recipient, credentials or message text.
                logger.LogError("Account mail delivery failed ({ErrorType}). Check SMTP and TLS settings.", ex.GetType().Name);
            }
        }
    }

    private async Task DeliverAsync(Delivery request, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AdminAccountDbContext>();
        var accounts = db.Accounts.Where(a => a.Enabled && a.GoogleSubject == null);
        accounts = request.ChangedAccountId is int id
            ? accounts.Where(a => a.Id == id)
            : accounts.Where(a => a.NormalizedUsername == request.Username);
        var recipient = await (from a in accounts
                               join p in db.Profiles on a.Id equals p.AccountId
                               select new { a.Id, a.Username, a.PasswordVersion, p.ContactEmail })
            .SingleOrDefaultAsync(ct);
        if (recipient == null || ValidEmail(recipient.ContactEmail) is not string email) return;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("RoboLab", sender!));
        message.To.Add(MailboxAddress.Parse(email));
        if (request.ChangedAccountId != null)
        {
            message.Subject = "RoboLab · Mật khẩu đã thay đổi";
            message.Body = new TextPart("plain") { Text =
                "Mật khẩu tài khoản RoboLab của bạn vừa được thay đổi. Nếu bạn không thực hiện thao tác này, " +
                "hãy dùng chức năng Quên mật khẩu trên RoboLab và liên hệ bộ phận hỗ trợ." };
        }
        else
        {
            if (!string.Equals(email, request.Email, StringComparison.OrdinalIgnoreCase)) return;
            var cooldown = ("password-link", recipient.Id, recipient.PasswordVersion);
            if (cache.TryGetValue(cooldown, out _)) return;
            var code = links.Issue(new(recipient.Id, recipient.PasswordVersion, email));
            // A fragment is not included in the HTTP request or access logs.
            var url = new Uri(publicUrl!, "/tai-khoan/dat-lai-mat-khau#code=" + code);
            message.Subject = request.Invite ? "RoboLab · Tạo mật khẩu cho tài khoản mới" : "RoboLab · Đặt lại mật khẩu";
            var introduction = request.Invite
                ? $"Bạn được mời sử dụng RoboLab với tên đăng nhập {recipient.Username}. Hãy tạo mật khẩu của riêng bạn."
                : "Bạn đã yêu cầu đặt lại mật khẩu RoboLab.";
            message.Body = new TextPart("plain") { Text =
                $"{introduction}\n\n{url.AbsoluteUri}\n\nLiên kết chỉ dùng một lần và có hiệu lực trong {links.LifetimeMinutes} phút. " +
                "Không chia sẻ liên kết này. Nếu bạn không yêu cầu, hãy bỏ qua email." };
            cache.Set(cooldown, true, TimeSpan.FromMinutes(1));
        }

        var transport = Transport();
        try
        {
            await SendAsync(message, transport, ct);
        }
        catch (SmtpCommandException ex) when ((int)ex.StatusCode is >= 400 and < 500)
        {
            // The server explicitly declined the message temporarily. Retry once
            // with the same message and link, within the original delivery timeout.
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
            await SendAsync(message, transport, ct);
        }
    }

    private SecureSocketOptions Transport()
    {
        var localTest = environment.IsDevelopment() && IPAddress.TryParse(host, out var ip) &&
            IPAddress.IsLoopback(ip) && string.IsNullOrEmpty(user);
        return localTest ? SecureSocketOptions.None :
            port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
    }

    private async Task SendAsync(MimeMessage message, SecureSocketOptions transport, CancellationToken ct)
    {
        using var client = new SmtpClient();
        await client.ConnectAsync(host!, port, transport, ct);
        if (!string.IsNullOrEmpty(user)) await client.AuthenticateAsync(user, password!, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
