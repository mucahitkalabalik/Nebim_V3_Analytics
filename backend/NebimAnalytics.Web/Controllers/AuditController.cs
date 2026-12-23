using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using NebimAnalytics.Web.Data;
using NebimAnalytics.Web.Models;

namespace NebimAnalytics.Web.Controllers;

[Route("api/audit")]
[ApiController]
[Authorize(Roles = AppRoles.Admin)]
[EnableRateLimiting("api")]
public class AuditController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public AuditController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetLogs([FromQuery] int take = 150)
    {
        take = Math.Clamp(take, 10, 500);
        var logs = await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(l => l.CreatedAt)
            .Take(take)
            .Select(l => new AuditLogDto
            {
                Id = l.Id,
                UserEmail = l.UserEmail,
                Action = l.Action,
                Target = l.Target,
                IpAddress = l.IpAddress,
                Details = l.Details,
                IsSuccess = l.IsSuccess,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();

        return Ok(logs);
    }
}
