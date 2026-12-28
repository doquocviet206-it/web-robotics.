using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace web_robotics.Services;

// Only the mailed link carries the protected data. The account version is consumed
// atomically with the password update, even when two clients submit the same link.
public sealed class PasswordResetLinks(IDataProtectionProvider provider, IConfiguration config)
{
    private readonly ITimeLimitedDataProtector protector = provider
        .CreateProtector("RoboLab.Account.PasswordReset.v1").ToTimeLimitedDataProtector();

    public int LifetimeMinutes { get; } = Math.Clamp(config.GetValue("PasswordReset:LifetimeMinutes", 30), 1, 60);
    public sealed record Ticket(int AccountId, int Version, string Email);

    public string Issue(Ticket ticket) =>
        protector.Protect(JsonSerializer.Serialize(ticket), TimeSpan.FromMinutes(LifetimeMinutes));

    public Ticket? Read(string? code, out DateTimeOffset expiry)
    {
        expiry = default;
        if (string.IsNullOrEmpty(code) || code.Length > 4096) return null;
        try
        {
            return JsonSerializer.Deserialize<Ticket>(protector.Unprotect(code, out expiry));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or JsonException)
        {
            return null;
        }
    }
}
