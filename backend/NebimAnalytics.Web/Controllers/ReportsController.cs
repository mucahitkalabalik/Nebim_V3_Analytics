using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using NebimAnalytics.Web.Data;
using NebimAnalytics.Web.Models;
using NebimAnalytics.Web.Services;

namespace NebimAnalytics.Web.Controllers;

[Route("api/reports")]
[ApiController]
[Authorize]
[EnableRateLimiting("api")]
public class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NebimExcelImportService _importer;
    private readonly AuditService _audit;

    public ReportsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        NebimExcelImportService importer,
        AuditService audit)
    {
        _db = db;
        _userManager = userManager;
        _importer = importer;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> ListReports()
    {
        var user = await _userManager.GetUserAsync(User);
        var allowedStore = user?.AllowedStoreCode;

        var reports = await _db.WeeklyReports
            .Include(r => r.UploadedByUser)
            .OrderByDescending(r => r.WeekEndDate)
            .ThenByDescending(r => r.UploadedAt)
            .Select(r => new WeeklyReportSummaryDto
            {
                Id = r.Id,
                Title = r.Title,
                FileName = r.FileName,
                WeekStartDate = r.WeekStartDate,
                WeekEndDate = r.WeekEndDate,
                PeriodDays = r.PeriodDays,
                TotalSkuCount = r.TotalSkuCount,
                TotalSalesQty = r.TotalSalesQty,
                TotalInventoryQty = r.TotalInventoryQty,
                TotalRevenue = r.TotalRevenue,
                Notes = r.Notes,
                UploadedByName = r.UploadedByUser != null ? r.UploadedByUser.FullName : "Sistem",
                UploadedAt = r.UploadedAt
            })
            .ToListAsync();

        // Mağaza kısıtlı kullanıcı varsa toplamları sadece izin verilen mağazaya göre hesapla
        if (!string.IsNullOrWhiteSpace(allowedStore))
        {
            foreach (var r in reports)
            {
                var scoped = await _db.ReportEntries
                    .Where(e => e.WeeklyReportId == r.Id && e.Store.Code == allowedStore)
                    .GroupBy(e => e.WeeklyReportId)
                    .Select(g => new
                    {
                        Sku = g.Select(x => x.ProductId).Distinct().Count(),
                        Sales = g.Sum(x => x.SalesQty ?? 0),
                        Inv = g.Sum(x => x.InventoryQty ?? 0),
                        Rev = g.Sum(x => (x.SalesQty ?? 0) * x.SalePrice)
                    })
                    .FirstOrDefaultAsync();

                if (scoped is not null)
                {
                    r.TotalSkuCount = scoped.Sku;
                    r.TotalSalesQty = scoped.Sales;
                    r.TotalInventoryQty = scoped.Inv;
                    r.TotalRevenue = Math.Round(scoped.Rev, 2);
                }
                else
                {
                    r.TotalSkuCount = 0;
                    r.TotalSalesQty = 0;
                    r.TotalInventoryQty = 0;
                    r.TotalRevenue = 0;
                }
            }
        }

        return Ok(reports);
    }

    [HttpGet("{id:int}/data")]
    public async Task<IActionResult> GetReportData(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        var allowedStore = user?.AllowedStoreCode;

        var report = await _db.WeeklyReports
            .Include(r => r.UploadedByUser)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report is null)
            return NotFound(new { message = "Haftalık rapor bulunamadı." });

        var stores = await _db.Stores
            .Where(s => s.IsActive && (allowedStore == null || s.Code == allowedStore))
            .OrderBy(s => s.Code)
            .ToListAsync();

        var storeIds = stores.Select(s => s.Id).ToHashSet();

        var entries = await _db.ReportEntries
            .AsNoTracking()
            .Include(e => e.Product)
                .ThenInclude(p => p.Brand)
            .Include(e => e.Store)
            .Where(e => e.WeeklyReportId == id && storeIds.Contains(e.StoreId))
            .ToListAsync();

        var store1Code = stores.ElementAtOrDefault(0)?.Code;
        var store2Code = stores.ElementAtOrDefault(1)?.Code;

        // Vue panelinin kullandığı kompakt dizi formatına dönüştür:
        // [brand, name, cost, price, s1Sales, s1Inv, s2Sales, s2Inv]
        var rows = entries
            .GroupBy(e => e.ProductId)
            .Select(g =>
            {
                var first = g.First();
                var s1 = store1Code is not null ? g.FirstOrDefault(x => x.Store.Code == store1Code) : null;
                var s2 = store2Code is not null ? g.FirstOrDefault(x => x.Store.Code == store2Code) : null;

                return new object?[]
                {
                    first.Product.Brand.Name,
                    first.Product.Name,
                    (double)first.CostPrice,
                    (double)first.SalePrice,
                    s1?.SalesQty,
                    s1?.InventoryQty,
                    s2?.SalesQty,
                    s2?.InventoryQty
                };
            })
            .OrderBy(r => (string)r[0]!)
            .ThenBy(r => (string)r[1]!)
            .ToList();

        var metaStores = new List<StoreDto>();
        if (stores.Count > 0)
        {
            metaStores.Add(new StoreDto
            {
                Id = "umraniye",
                Code = stores[0].Code,
                Name = stores[0].Name,
                ShortName = stores[0].ShortName,
                Color = stores[0].ColorHex
            });
        }
        if (stores.Count > 1)
        {
            metaStores.Add(new StoreDto
            {
                Id = "avcilar",
                Code = stores[1].Code,
                Name = stores[1].Name,
                ShortName = stores[1].ShortName,
                Color = stores[1].ColorHex
            });
        }
        else if (stores.Count == 1)
        {
            // Tek mağaza yetkili kullanıcı için ikinci slot pasif/boş tanımlı kalır
            metaStores.Add(new StoreDto
            {
                Id = "avcilar",
                Code = "-",
                Name = "Yetki Dışı",
                ShortName = "Yetki Dışı",
                Color = "#94A3B8"
            });
        }

        return Ok(new
        {
            meta = new
            {
                reportId = report.Id,
                title = report.Title,
                fileName = report.FileName,
                weekStartDate = report.WeekStartDate,
                weekEndDate = report.WeekEndDate,
                periodDays = report.PeriodDays,
                notes = report.Notes,
                uploadedByName = report.UploadedByUser?.FullName ?? "Sistem",
                uploadedAt = report.UploadedAt,
                source = "SQL Server (ASP.NET Core MVC)",
                scopedStoreCode = allowedStore,
                stores = metaStores
            },
            rows
        });
    }

    [HttpGet("compare")]
    public async Task<IActionResult> CompareReports([FromQuery] int currentId, [FromQuery] int previousId)
    {
        var user = await _userManager.GetUserAsync(User);
        var allowedStore = user?.AllowedStoreCode;

        var curr = await _db.WeeklyReports.FindAsync(currentId);
        var prev = await _db.WeeklyReports.FindAsync(previousId);
        if (curr is null || prev is null)
            return NotFound(new { message = "Karşılaştırılacak raporlardan biri bulunamadı." });

        var currAgg = await AggregateReportAsync(currentId, allowedStore);
        var prevAgg = await AggregateReportAsync(previousId, allowedStore);

        return Ok(new
        {
            current = new { id = curr.Id, title = curr.Title, curr.WeekStartDate, curr.WeekEndDate, metrics = currAgg },
            previous = new { id = prev.Id, title = prev.Title, prev.WeekStartDate, prev.WeekEndDate, metrics = prevAgg },
            delta = new
            {
                salesDiff = currAgg.Sales - prevAgg.Sales,
                salesPct = prevAgg.Sales > 0 ? Math.Round((double)(currAgg.Sales - prevAgg.Sales) / prevAgg.Sales * 100, 1) : 0,
                revenueDiff = Math.Round(currAgg.Revenue - prevAgg.Revenue, 2),
                revenuePct = prevAgg.Revenue > 0 ? Math.Round((double)(currAgg.Revenue - prevAgg.Revenue) / (double)prevAgg.Revenue * 100, 1) : 0,
                profitDiff = Math.Round(currAgg.Profit - prevAgg.Profit, 2),
                inventoryDiff = currAgg.Inventory - prevAgg.Inventory
            }
        });
    }

    [HttpPost("upload")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadWeeklyExcel([FromForm] ReportUploadRequest request, CancellationToken ct)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        try
        {
            var result = await _importer.ImportAsync(
                request.File,
                request.Title,
                request.WeekStartDate,
                request.WeekEndDate,
                request.Notes,
                user.Id,
                ct);

            await _audit.LogAsync(
                HttpContext,
                "REPORT_UPLOADED",
                result.Report.FileName,
                $"Rapor ID: {result.Report.Id}, {result.ImportedSkuCount} SKU, {result.TotalSalesQty} satış");

            return Ok(new
            {
                message = "Haftalık Excel raporu başarıyla SQL Server veritabanına kaydedildi.",
                reportId = result.Report.Id,
                skuCount = result.ImportedSkuCount,
                totalSales = result.TotalSalesQty,
                totalInventory = result.TotalInventoryQty,
                totalRevenue = result.TotalRevenue
            });
        }
        catch (InvalidOperationException ex)
        {
            await _audit.LogAsync(
                HttpContext,
                "REPORT_UPLOAD_FAILED",
                request.File?.FileName ?? "unknown",
                ex.Message,
                isSuccess: false);
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReport(int id)
    {
        var report = await _db.WeeklyReports.FindAsync(id);
        if (report is null)
            return NotFound(new { message = "Rapor bulunamadı." });

        var count = await _db.WeeklyReports.CountAsync();
        if (count <= 1)
            return BadRequest(new { message = "Sistemde en az bir haftalık rapor kalmalıdır." });

        var title = report.Title;
        var fileName = report.FileName;
        _db.WeeklyReports.Remove(report);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(HttpContext, "REPORT_DELETED", fileName, $"Silinen rapor: {title} (ID: {id})");
        return Ok(new { message = "Rapor veritabanından silindi." });
    }

    [HttpGet("{id:int}/export")]
    public async Task<IActionResult> ExportReport(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        var allowedStore = user?.AllowedStoreCode;

        var report = await _db.WeeklyReports.FindAsync(id);
        if (report is null) return NotFound();

        var entries = await _db.ReportEntries
            .AsNoTracking()
            .Include(e => e.Product).ThenInclude(p => p.Brand)
            .Include(e => e.Store)
            .Where(e => e.WeeklyReportId == id && (allowedStore == null || e.Store.Code == allowedStore))
            .OrderBy(e => e.Product.Brand.Name)
            .ThenBy(e => e.Product.Name)
            .ThenBy(e => e.Store.Code)
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Rapor");

        string[] headers = ["Marka", "Ürün Adı", "Mağaza Kodu", "Mağaza", "Alış Fiyatı", "Satış Fiyatı", "Satış Miktarı", "Envanter"];
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
        }

        int row = 2;
        foreach (var e in entries)
        {
            // Formula injection koruması
            ws.Cell(row, 1).Value = NebimExcelImportService.SanitizeExcelCell(e.Product.Brand.Name);
            ws.Cell(row, 2).Value = NebimExcelImportService.SanitizeExcelCell(e.Product.Name);
            ws.Cell(row, 3).Value = NebimExcelImportService.SanitizeExcelCell(e.Store.Code);
            ws.Cell(row, 4).Value = NebimExcelImportService.SanitizeExcelCell(e.Store.Name);
            ws.Cell(row, 5).Value = e.CostPrice;
            ws.Cell(row, 6).Value = e.SalePrice;
            ws.Cell(row, 7).Value = e.SalesQty ?? 0;
            ws.Cell(row, 8).Value = e.InventoryQty ?? 0;
            row++;
        }

        ws.Columns().AdjustToContents();

        await using var ms = new MemoryStream();
        wb.SaveAs(ms);
        await _audit.LogAsync(HttpContext, "REPORT_EXPORTED", report.FileName, $"Rapor ID: {id} Excel olarak indirildi.");

        return File(
            ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"nebim-rapor-{report.WeekStartDate:yyyyMMdd}.xlsx");
    }

    private async Task<AggMetrics> AggregateReportAsync(int reportId, string? allowedStore)
    {
        var query = _db.ReportEntries
            .AsNoTracking()
            .Where(e => e.WeeklyReportId == reportId && (allowedStore == null || e.Store.Code == allowedStore));

        var list = await query
            .Select(e => new { e.SalesQty, e.InventoryQty, e.CostPrice, e.SalePrice })
            .ToListAsync();

        var sales = list.Sum(x => x.SalesQty ?? 0);
        var inv = list.Sum(x => x.InventoryQty ?? 0);
        var rev = list.Sum(x => (x.SalesQty ?? 0) * x.SalePrice);
        var prof = list.Sum(x => (x.SalesQty ?? 0) * (x.SalePrice - x.CostPrice));

        return new AggMetrics(sales, inv, Math.Round(rev, 2), Math.Round(prof, 2));
    }

    private sealed record AggMetrics(int Sales, int Inventory, decimal Revenue, decimal Profit);
}
