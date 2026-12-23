using System.ComponentModel.DataAnnotations;

namespace NebimAnalytics.Web.Models;

public class LoginRequest
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [MaxLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [MinLength(8, ErrorMessage = "Yeni şifre en az 8 karakter olmalıdır.")]
    [MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;
}

public class CreateUserRequest
{
    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [MaxLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MinLength(8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Rol seçimi zorunludur.")]
    public string Role { get; set; } = AppRoles.Viewer;

    [MaxLength(20)]
    public string? AllowedStoreCode { get; set; }
}

public class UpdateUserRequest
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = AppRoles.Viewer;

    public bool IsActive { get; set; } = true;

    [MaxLength(20)]
    public string? AllowedStoreCode { get; set; }
}

public class ResetPasswordRequest
{
    [Required]
    [MinLength(8, ErrorMessage = "Yeni şifre en az 8 karakter olmalıdır.")]
    [MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;
}

public class UserSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = AppRoles.Viewer;
    public bool IsActive { get; set; }
    public string? AllowedStoreCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsLockedOut { get; set; }
}

public class StoreDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string Color { get; set; } = "#4F46E5";
}

public class WeeklyReportSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public DateOnly WeekStartDate { get; set; }
    public DateOnly WeekEndDate { get; set; }
    public int PeriodDays { get; set; }
    public int TotalSkuCount { get; set; }
    public int TotalSalesQty { get; set; }
    public int TotalInventoryQty { get; set; }
    public decimal TotalRevenue { get; set; }
    public string? Notes { get; set; }
    public string? UploadedByName { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class ReportUploadRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;

    [MaxLength(120)]
    public string? Title { get; set; }

    public DateOnly? WeekStartDate { get; set; }
    public DateOnly? WeekEndDate { get; set; }

    [MaxLength(400)]
    public string? Notes { get; set; }
}

public class AuditLogDto
{
    public long Id { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string? Details { get; set; }
    public bool IsSuccess { get; set; }
    public DateTime CreatedAt { get; set; }
}
