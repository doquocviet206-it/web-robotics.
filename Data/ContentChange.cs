using System.Security.Claims;

namespace web_robotics.Data;

public sealed class ContentChange
{
    public long Id { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public string Actor { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Target { get; set; } = "";
    public string Operation { get; set; } = "";
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }

    public static string Author(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
            ? $"{user.Identity.Name} (#{user.FindFirstValue(ClaimTypes.NameIdentifier)})"
            : "Khách";
}
