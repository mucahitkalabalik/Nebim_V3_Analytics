using Microsoft.AspNetCore.Identity;

namespace NebimAnalytics.Web.Models;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Viewer = "Viewer";

    public static readonly string[] All = [Admin, Manager, Viewer];
}

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Opsiyonel mağaza kısıtı (ör. "3401" = sadece Ümraniye, "3402" = sadece Avcılar, null = tüm mağazalar).
    /// Sunucu tarafında her sorguda zorunlu olarak uygulanır.
    /// </summary>
    public string? AllowedStoreCode { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

public class Store
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#4F46E5";
    public bool IsActive { get; set; } = true;

    public ICollection<ReportEntry> ReportEntries { get; set; } = new List<ReportEntry>();
}

public class Brand
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Product
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public string Name { get; set; } = string.Empty;

    public ICollection<ReportEntry> ReportEntries { get; set; } = new List<ReportEntry>();
}

public class WeeklyReport
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FileHashSha256 { get; set; } = string.Empty;
    public DateOnly WeekStartDate { get; set; }
    public DateOnly WeekEndDate { get; set; }
    public int PeriodDays { get; set; } = 7;
    public int TotalSkuCount { get; set; }
    public int TotalSalesQty { get; set; }
    public int TotalInventoryQty { get; set; }
    public decimal TotalRevenue { get; set; }
    public string? Notes { get; set; }

    public string? UploadedByUserId { get; set; }
    public ApplicationUser? UploadedByUser { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ReportEntry> Entries { get; set; } = new List<ReportEntry>();
}

public class ReportEntry
{
    public long Id { get; set; }
    public int WeeklyReportId { get; set; }
    public WeeklyReport WeeklyReport { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int StoreId { get; set; }
    public Store Store { get; set; } = null!;

    public decimal CostPrice { get; set; }
    public decimal SalePrice { get; set; }
    public int? SalesQty { get; set; }
    public int? InventoryQty { get; set; }
}

public class AuditLog
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    public string UserEmail { get; set; } = "anonim";
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string? Details { get; set; }
    public bool IsSuccess { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
