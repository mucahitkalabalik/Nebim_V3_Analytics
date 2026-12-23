using NebimAnalytics.Web.Data;
using NebimAnalytics.Web.Models;

namespace NebimAnalytics.Web.Services;

public class AuditService
{
    private readonly ApplicationDbContext _db;

    public AuditService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(
        HttpContext httpContext,
        string action,
        string target,
        string? details = null,
        bool isSuccess = true,
        string? overrideUserEmail = null,
        string? overrideUserId = null)
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var email = overrideUserEmail
            ?? httpContext.User.Identity?.Name
            ?? "anonim";
        var userId = overrideUserId
            ?? httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        var entry = new AuditLog
        {
            UserId = userId,
            UserEmail = Truncate(email, 160),
            Action = Truncate(action, 80),
            Target = Truncate(target, 200),
            IpAddress = Truncate(ip, 64),
            Details = details is null ? null : Truncate(details, 500),
            IsSuccess = isSuccess,
            CreatedAt = DateTime.UtcNow
        };

        _db.AuditLogs.Add(entry);
        await _db.SaveChangesAsync();
    }

    private static string Truncate(string value, int maxLen)
        => value.Length <= maxLen ? value : value[..maxLen];
}
