using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NebimAnalytics.Web.Models;

namespace NebimAnalytics.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        // LocalDB / SQL Server şemasını oluştur
        await db.Database.EnsureCreatedAsync();

        // 1) Rolleri oluştur
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2) Örnek kullanıcıları oluştur (parolalar env var ile değiştirilebilir)
        await EnsureUserAsync(
            userManager,
            email: "admin@nebimpanel.local",
            fullName: "Sistem Yöneticisi",
            role: AppRoles.Admin,
            password: Environment.GetEnvironmentVariable("NEBIM_ADMIN_PASSWORD") ?? "Admin123!",
            allowedStoreCode: null,
            logger);

        await EnsureUserAsync(
            userManager,
            email: "yonetici@nebimpanel.local",
            fullName: "Rapor Yöneticisi",
            role: AppRoles.Manager,
            password: Environment.GetEnvironmentVariable("NEBIM_MANAGER_PASSWORD") ?? "Manager123!",
            allowedStoreCode: null,
            logger);

        await EnsureUserAsync(
            userManager,
            email: "izleyici@nebimpanel.local",
            fullName: "Mağaza İzleyici (Salt Okunur)",
            role: AppRoles.Viewer,
            password: Environment.GetEnvironmentVariable("NEBIM_VIEWER_PASSWORD") ?? "Viewer123!",
            allowedStoreCode: null,
            logger);

        // 3) Varsayılan mağazalar (3401 Ümraniye, 3402 Avcılar)
        var store1 = await db.Stores.FirstOrDefaultAsync(s => s.Code == "3401");
        if (store1 is null)
        {
            store1 = new Store { Code = "3401", Name = "Ümraniye Mağazası", ShortName = "Ümraniye", ColorHex = "#4F46E5" };
            db.Stores.Add(store1);
        }
        var store2 = await db.Stores.FirstOrDefaultAsync(s => s.Code == "3402");
        if (store2 is null)
        {
            store2 = new Store { Code = "3402", Name = "Avcılar Mağazası", ShortName = "Avcılar", ColorHex = "#0D9488" };
            db.Stores.Add(store2);
        }
        await db.SaveChangesAsync();

        // 4) İlk 7gün.xlsx verisini SQL Server'a aktar (eğer henüz hiç rapor yoksa)
        if (!await db.WeeklyReports.AnyAsync())
        {
            var seedPath = Path.Combine(env.ContentRootPath, "Data", "seed-7gun.json");
            if (File.Exists(seedPath))
            {
                var json = await File.ReadAllTextAsync(seedPath, Encoding.UTF8);
                var payload = JsonSerializer.Deserialize<SeedPayload>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (payload?.Rows is { Count: > 0 })
                {
                    var admin = await userManager.FindByEmailAsync("admin@nebimpanel.local");
                    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();

                    var totalSales = payload.Rows.Sum(r => (r.USales ?? 0) + (r.ASales ?? 0));
                    var totalInv = payload.Rows.Sum(r => (r.UInv ?? 0) + (r.AInv ?? 0));
                    var totalRev = payload.Rows.Sum(r => ((r.USales ?? 0) + (r.ASales ?? 0)) * r.Price);

                    var report = new WeeklyReport
                    {
                        Title = "Başlangıç Raporu · 7gün.xlsx",
                        FileName = "7gün.xlsx",
                        FileHashSha256 = hash,
                        WeekStartDate = new DateOnly(2026, 12, 16),
                        WeekEndDate = new DateOnly(2026, 12, 22),
                        PeriodDays = 7,
                        TotalSkuCount = payload.Rows.Count,
                        TotalSalesQty = totalSales,
                        TotalInventoryQty = totalInv,
                        TotalRevenue = Math.Round(totalRev, 2),
                        Notes = "Nebim V3 başlangıç verisi otomatik olarak SQL Server veritabanına yüklendi.",
                        UploadedByUserId = admin?.Id,
                        UploadedAt = DateTime.UtcNow
                    };

                    db.WeeklyReports.Add(report);
                    await db.SaveChangesAsync();

                    var brandDict = new Dictionary<string, Brand>(StringComparer.OrdinalIgnoreCase);
                    foreach (var bName in payload.Rows.Select(r => r.Brand).Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        var brand = new Brand { Name = bName };
                        db.Brands.Add(brand);
                        brandDict[bName] = brand;
                    }
                    await db.SaveChangesAsync();

                    var prodDict = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
                    foreach (var row in payload.Rows)
                    {
                        var b = brandDict[row.Brand];
                        var key = $"{b.Id}|{row.Name}";
                        if (!prodDict.ContainsKey(key))
                        {
                            var prod = new Product { BrandId = b.Id, Name = row.Name };
                            db.Products.Add(prod);
                            prodDict[key] = prod;
                        }
                    }
                    await db.SaveChangesAsync();

                    var entries = new List<ReportEntry>();
                    foreach (var row in payload.Rows)
                    {
                        var b = brandDict[row.Brand];
                        var prod = prodDict[$"{b.Id}|{row.Name}"];

                        if (row.USales is not null || row.UInv is not null)
                        {
                            entries.Add(new ReportEntry
                            {
                                WeeklyReportId = report.Id,
                                ProductId = prod.Id,
                                StoreId = store1.Id,
                                CostPrice = row.Cost,
                                SalePrice = row.Price,
                                SalesQty = row.USales,
                                InventoryQty = row.UInv
                            });
                        }

                        if (row.ASales is not null || row.AInv is not null)
                        {
                            entries.Add(new ReportEntry
                            {
                                WeeklyReportId = report.Id,
                                ProductId = prod.Id,
                                StoreId = store2.Id,
                                CostPrice = row.Cost,
                                SalePrice = row.Price,
                                SalesQty = row.ASales,
                                InventoryQty = row.AInv
                            });
                        }
                    }

                    db.ReportEntries.AddRange(entries);
                    db.AuditLogs.Add(new AuditLog
                    {
                        UserId = admin?.Id,
                        UserEmail = "sistem",
                        Action = "SEED_IMPORT",
                        Target = "7gün.xlsx",
                        IpAddress = "127.0.0.1",
                        Details = $"{payload.Rows.Count} SKU, {totalSales} satış, {totalInv} envanter SQL Server'a eklendi.",
                        IsSuccess = true,
                        CreatedAt = DateTime.UtcNow
                    });
                    await db.SaveChangesAsync();

                    logger.LogInformation("Initial 7gün.xlsx dataset seeded into SQL Server: {Count} SKUs.", payload.Rows.Count);
                }
            }
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string role,
        string password,
        string? allowedStoreCode,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                IsActive = true,
                AllowedStoreCode = allowedStoreCode,
                CreatedAt = DateTime.UtcNow
            };
            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, role);
                logger.LogInformation("Seeded user {Email} with role {Role}.", email, role);
            }
            else
            {
                logger.LogWarning("Could not seed user {Email}: {Errors}",
                    email, string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private sealed class SeedPayload
    {
        public List<SeedRow> Rows { get; set; } = [];
    }

    private sealed class SeedRow
    {
        public string Brand { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Cost { get; set; }
        public decimal Price { get; set; }
        public int? USales { get; set; }
        public int? UInv { get; set; }
        public int? ASales { get; set; }
        public int? AInv { get; set; }
    }
}
