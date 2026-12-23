using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NebimAnalytics.Web.Models;
using NebimAnalytics.Web.Services;

namespace NebimAnalytics.Web.Controllers;

[Route("api/auth")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAntiforgery _antiforgery;
    private readonly AuditService _audit;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IAntiforgery antiforgery,
        AuditService audit)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _antiforgery = antiforgery;
        _audit = audit;
    }

    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult GetCsrfToken()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    [HttpGet("me")]
    [AllowAnonymous]
    public async Task<IActionResult> Me()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Unauthorized(new { message = "Oturum açık değil." });

        var user = await _userManager.GetUserAsync(User);
        if (user is null || !user.IsActive)
        {
            await _signInManager.SignOutAsync();
            return Unauthorized(new { message = "Hesap bulunamadı veya pasif durumda." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            fullName = user.FullName,
            role = roles.FirstOrDefault() ?? AppRoles.Viewer,
            allowedStoreCode = user.AllowedStoreCode,
            lastLoginAt = user.LastLoginAt
        });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Lütfen e-posta ve şifre alanlarını doğru doldurun." });

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
        {
            await _audit.LogAsync(HttpContext, "LOGIN_FAILED", email,
                user is null ? "Kullanıcı bulunamadı" : "Hesap pasif",
                isSuccess: false, overrideUserEmail: email);
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            request.RememberMe,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            await _audit.LogAsync(HttpContext, "LOGIN_LOCKED", email,
                "Çok fazla başarısız deneme nedeniyle hesap geçici kilitlendi.",
                isSuccess: false, overrideUserEmail: email, overrideUserId: user.Id);
            return StatusCode(StatusCodes.Status423Locked,
                new { message = "Çok fazla başarısız deneme. Hesabınız güvenlik nedeniyle 15 dakika kilitlendi." });
        }

        if (!result.Succeeded)
        {
            await _audit.LogAsync(HttpContext, "LOGIN_FAILED", email,
                "Hatalı şifre denemesi",
                isSuccess: false, overrideUserEmail: email, overrideUserId: user.Id);
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        await _audit.LogAsync(HttpContext, "LOGIN_SUCCESS", email,
            $"Rol: {roles.FirstOrDefault() ?? AppRoles.Viewer}",
            isSuccess: true, overrideUserEmail: email, overrideUserId: user.Id);

        // Oturum yenilendiğinde yeni CSRF token döndür
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);

        return Ok(new
        {
            user = new
            {
                id = user.Id,
                email = user.Email,
                fullName = user.FullName,
                role = roles.FirstOrDefault() ?? AppRoles.Viewer,
                allowedStoreCode = user.AllowedStoreCode,
                lastLoginAt = user.LastLoginAt
            },
            csrfToken = tokens.RequestToken
        });
    }

    [HttpPost("logout")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var email = User.Identity?.Name ?? "anonim";
        await _audit.LogAsync(HttpContext, "LOGOUT", email, "Kullanıcı çıkış yaptı.");
        await _signInManager.SignOutAsync();
        return Ok(new { message = "Başarıyla çıkış yapıldı." });
    }

    [HttpPost("change-password")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Lütfen şifre alanlarını kontrol edin." });

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var err = string.Join(" ", result.Errors.Select(e => e.Description));
            await _audit.LogAsync(HttpContext, "PASSWORD_CHANGE_FAILED", user.Email ?? user.Id, err, isSuccess: false);
            return BadRequest(new { message = err });
        }

        await _signInManager.RefreshSignInAsync(user);
        await _audit.LogAsync(HttpContext, "PASSWORD_CHANGED", user.Email ?? user.Id, "Kullanıcı şifresini güncelledi.");
        return Ok(new { message = "Şifreniz başarıyla güncellendi." });
    }
}
