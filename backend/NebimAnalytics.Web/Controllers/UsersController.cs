using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using NebimAnalytics.Web.Models;
using NebimAnalytics.Web.Services;

namespace NebimAnalytics.Web.Controllers;

[Route("api/users")]
[ApiController]
[Authorize(Roles = AppRoles.Admin)]
[EnableRateLimiting("api")]
public class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditService _audit;

    public UsersController(UserManager<ApplicationUser> userManager, AuditService audit)
    {
        _userManager = userManager;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> ListUsers()
    {
        var users = await _userManager.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();

        var dtos = new List<UserSummaryDto>(users.Count);
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var isLocked = await _userManager.IsLockedOutAsync(u);
            dtos.Add(new UserSummaryDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                Role = roles.FirstOrDefault() ?? AppRoles.Viewer,
                IsActive = u.IsActive,
                AllowedStoreCode = u.AllowedStoreCode,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                IsLockedOut = isLocked
            });
        }

        return Ok(dtos);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Lütfen tüm alanları geçerli şekilde doldurun." });

        if (!AppRoles.All.Contains(request.Role))
            return BadRequest(new { message = "Geçersiz rol seçimi." });

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return Conflict(new { message = "Bu e-posta adresi zaten kayıtlı." });

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = request.FullName.Trim(),
            IsActive = true,
            AllowedStoreCode = string.IsNullOrWhiteSpace(request.AllowedStoreCode)
                ? null
                : request.AllowedStoreCode.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });

        await _userManager.AddToRoleAsync(user, request.Role);
        await _audit.LogAsync(HttpContext, "USER_CREATED", email,
            $"Rol: {request.Role}, Mağaza kısıtı: {user.AllowedStoreCode ?? "Tümü"}");

        return Ok(new
        {
            message = "Kullanıcı başarıyla oluşturuldu.",
            id = user.Id
        });
    }

    [HttpPut("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Lütfen alanları kontrol edin." });

        if (!AppRoles.All.Contains(request.Role))
            return BadRequest(new { message = "Geçersiz rol seçimi." });

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
            return NotFound(new { message = "Kullanıcı bulunamadı." });

        // Kendi Admin yetkisini/hesabını yanlışlıkla kilitlemeyi engelle
        var currentUserId = _userManager.GetUserId(User);
        if (user.Id == currentUserId && (!request.IsActive || request.Role != AppRoles.Admin))
            return BadRequest(new { message = "Kendi Admin hesabınızı pasife alamaz veya rolünüzü düşüremezsiniz." });

        user.FullName = request.FullName.Trim();
        user.IsActive = request.IsActive;
        user.AllowedStoreCode = string.IsNullOrWhiteSpace(request.AllowedStoreCode)
            ? null
            : request.AllowedStoreCode.Trim();

        await _userManager.UpdateAsync(user);

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, request.Role);

        // Kilidi açık yap (Admin etkinleştirdiğinde)
        if (request.IsActive && await _userManager.IsLockedOutAsync(user))
            await _userManager.SetLockoutEndDateAsync(user, null);

        await _audit.LogAsync(HttpContext, "USER_UPDATED", user.Email ?? user.Id,
            $"Rol: {request.Role}, Aktif: {request.IsActive}, Mağaza: {user.AllowedStoreCode ?? "Tümü"}");

        return Ok(new { message = "Kullanıcı bilgileri güncellendi." });
    }

    [HttpPost("{id}/reset-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id, [FromBody] ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Geçerli bir şifre girin (en az 8 karakter)." });

        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound(new { message = "Kullanıcı bulunamadı." });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _audit.LogAsync(HttpContext, "USER_PASSWORD_RESET", user.Email ?? user.Id,
            "Admin tarafından şifre sıfırlandı.");

        return Ok(new { message = "Kullanıcı şifresi sıfırlandı." });
    }

    [HttpDelete("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (id == currentUserId)
            return BadRequest(new { message = "Kendi hesabınızı silemezsiniz." });

        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound(new { message = "Kullanıcı bulunamadı." });

        var email = user.Email ?? user.Id;
        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });

        await _audit.LogAsync(HttpContext, "USER_DELETED", email, "Kullanıcı silindi.");
        return Ok(new { message = "Kullanıcı silindi." });
    }
}
