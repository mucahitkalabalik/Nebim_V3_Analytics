using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using NebimAnalytics.Web.Data;
using NebimAnalytics.Web.Models;

namespace NebimAnalytics.Web.Services;

public class NebimExcelImportResult
{
    public WeeklyReport Report { get; set; } = null!;
    public int ImportedSkuCount { get; set; }
    public int TotalSalesQty { get; set; }
    public int TotalInventoryQty { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class NebimExcelImportService
{
    private static readonly CultureInfo TrCulture = new("tr-TR");
    private static readonly byte[] ZipMagicBytes = [0x50, 0x4B, 0x03, 0x04];

    private static readonly string[] KnownMultiWordBrands =
    [
        "SILA SELLA",
        "YUNUS EVREN",
        "ECRİN GİYİM",
        "ÖZTÜRK Ç.",
        "GOOD NİGHT",
        "STAR NOTTİ",
        "BİLDEM MODA",
        "MODA TAYT",
        "OUTLET ER",
        "ÇAMAŞIR BAHÇESİ",
        "NİDA COLLECTİON",
        "POLO SPEED",
        "QUICK MEN",
    ];

    private readonly ApplicationDbContext _db;
    private readonly long _maxUploadBytes;

    public NebimExcelImportService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _maxUploadBytes = config.GetValue<long>("Security:MaxUploadBytes", 10 * 1024 * 1024);
    }

    public async Task<NebimExcelImportResult> ImportAsync(
        IFormFile file,
        string? title,
        DateOnly? weekStartDate,
        DateOnly? weekEndDate,
        string? notes,
        string userId,
        CancellationToken ct = default)
    {
        // 1) Boyut ve uzantı doğrulaması
        if (file is null || file.Length == 0)
            throw new InvalidOperationException("Yüklenecek dosya boş olamaz.");

        if (file.Length > _maxUploadBytes)
            throw new InvalidOperationException($"Dosya boyutu maksimum {_maxUploadBytes / (1024 * 1024)} MB olabilir.");

        var safeFileName = Path.GetFileName(file.FileName);
        var ext = Path.GetExtension(safeFileName).ToLowerInvariant();
        if (ext != ".xlsx")
            throw new InvalidOperationException("Güvenlik nedeniyle yalnızca .xlsx (OOXML) formatı desteklenir.");

        // 2) Belleğe al, Magic Bytes (ZIP/XLSX imzası) & SHA-256 tekillik kontrolü yap
        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        if (bytes.Length < 4 ||
            bytes[0] != ZipMagicBytes[0] ||
            bytes[1] != ZipMagicBytes[1] ||
            bytes[2] != ZipMagicBytes[2] ||
            bytes[3] != ZipMagicBytes[3])
        {
            throw new InvalidOperationException("Dosya içeriği geçerli bir .xlsx Excel dosyası imzası taşımıyor.");
        }

        var sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var duplicate = await _db.WeeklyReports.AnyAsync(r => r.FileHashSha256 == sha256, ct);
        if (duplicate)
            throw new InvalidOperationException("Bu Excel dosyası daha önce veritabanına yüklenmiş (SHA-256 içerik eşleşmesi).");

        // 3) ClosedXML ile güvenli bellek-içi ayrıştırma (disk yazımı ve makro çalıştırma yok!)
        ms.Position = 0;
        using var workbook = new XLWorkbook(ms);
        var ws = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("Excel dosyasında okunabilir çalışma sayfası bulunamadı.");

        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow == 0)
            throw new InvalidOperationException("Excel sayfası boş.");

        int headerRow = -1;
        for (int r = 1; r <= Math.Min(25, lastRow); r++)
        {
            var rowText = string.Join(" ",
                Enumerable.Range(1, 10).Select(c => NormalizeTr(ws.Cell(r, c).GetFormattedString())));
            if (rowText.Contains("SATIŞ") && rowText.Contains("ENVANTER"))
            {
                headerRow = r;
                break;
            }
        }
        if (headerRow == -1) headerRow = 9;

        var store1Code = CleanText(ws.Cell(headerRow - 2, 4).GetFormattedString(), "3401");
        var store2Code = CleanText(ws.Cell(headerRow - 2, 6).GetFormattedString(), "3402");
        var store1Name = CleanText(ws.Cell(headerRow - 1, 4).GetFormattedString(), "Ümraniye Mağazası");
        var store2Name = CleanText(ws.Cell(headerRow - 1, 6).GetFormattedString(), "Avcılar Mağazası");

        var existingBrands = await _db.Brands.Select(b => b.Name).ToListAsync(ct);
        var knownBrandSet = new HashSet<string>(KnownMultiWordBrands.Concat(existingBrands), StringComparer.OrdinalIgnoreCase);

        var parsedRows = new List<ParsedRow>();
        for (int r = headerRow + 1; r <= lastRow; r++)
        {
            var rawName = ws.Cell(r, 1).GetFormattedString();
            if (string.IsNullOrWhiteSpace(rawName)) continue;

            var name = CollapseSpaces(rawName);
            var upper = NormalizeTr(name);
            if (upper.Contains("GENEL TOPLAM") || upper == "TOPLAM") continue;

            var cost = ReadDecimalOrNull(ws.Cell(r, 2));
            var price = ReadDecimalOrNull(ws.Cell(r, 3));
            if (cost is null && price is null) continue;

            parsedRows.Add(new ParsedRow(
                DetectBrand(name, knownBrandSet),
                name,
                cost ?? 0m,
                price ?? 0m,
                ReadIntOrNull(ws.Cell(r, 4)),
                ReadIntOrNull(ws.Cell(r, 5)),
                ReadIntOrNull(ws.Cell(r, 6)),
                ReadIntOrNull(ws.Cell(r, 7))
            ));
        }

        if (parsedRows.Count == 0)
            throw new InvalidOperationException("Geçerli ürün satırı bulunamadı. Lütfen Nebim V3 satış/envanter formatında bir dosya yükleyin.");

        // 4) Atomik transaction ile SQL Server'a kaydet
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var store1 = await GetOrCreateStoreAsync(store1Code, store1Name, "#4F46E5", ct);
        var store2 = await GetOrCreateStoreAsync(store2Code, store2Name, "#0D9488", ct);

        var periodDays = GuessPeriodDays(safeFileName);
        var end = weekEndDate ?? DateOnly.FromDateTime(DateTime.Today);
        var start = weekStartDate ?? end.AddDays(-(periodDays - 1));
        if (start > end) (start, end) = (end, start);
        periodDays = Math.Max(1, end.DayNumber - start.DayNumber + 1);

        var reportTitle = string.IsNullOrWhiteSpace(title)
            ? $"{start:dd.MM.yyyy} – {end:dd.MM.yyyy} ({periodDays} Gün)"
            : title.Trim();

        var totalSales = parsedRows.Sum(p => (p.Store1Sales ?? 0) + (p.Store2Sales ?? 0));
        var totalInv = parsedRows.Sum(p => (p.Store1Inv ?? 0) + (p.Store2Inv ?? 0));
        var totalRevenue = parsedRows.Sum(p => ((p.Store1Sales ?? 0) + (p.Store2Sales ?? 0)) * p.Price);

        var report = new WeeklyReport
        {
            Title = reportTitle,
            FileName = safeFileName,
            FileHashSha256 = sha256,
            WeekStartDate = start,
            WeekEndDate = end,
            PeriodDays = periodDays,
            TotalSkuCount = parsedRows.Count,
            TotalSalesQty = totalSales,
            TotalInventoryQty = totalInv,
            TotalRevenue = Math.Round(totalRevenue, 2),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            UploadedByUserId = userId,
            UploadedAt = DateTime.UtcNow
        };

        _db.WeeklyReports.Add(report);
        await _db.SaveChangesAsync(ct);

        // Marka & ürün önbelleği
        var brandCache = await _db.Brands.ToDictionaryAsync(b => b.Name, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var brandName in parsedRows.Select(p => p.Brand).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!brandCache.ContainsKey(brandName))
            {
                var brand = new Brand { Name = brandName };
                _db.Brands.Add(brand);
                brandCache[brandName] = brand;
            }
        }
        await _db.SaveChangesAsync(ct);

        var productCache = (await _db.Products.ToListAsync(ct))
            .ToDictionary(p => $"{p.BrandId}|{p.Name}", StringComparer.OrdinalIgnoreCase);

        foreach (var row in parsedRows)
        {
            var brand = brandCache[row.Brand];
            var pKey = $"{brand.Id}|{row.Name}";
            if (!productCache.ContainsKey(pKey))
            {
                var prod = new Product { BrandId = brand.Id, Name = row.Name };
                _db.Products.Add(prod);
                productCache[pKey] = prod;
            }
        }
        await _db.SaveChangesAsync(ct);

        // Yinelenen ürün satırları olursa son satırı baz al
        var entryMap = new Dictionary<(int ProductId, int StoreId), ReportEntry>();
        foreach (var row in parsedRows)
        {
            var brand = brandCache[row.Brand];
            var product = productCache[$"{brand.Id}|{row.Name}"];

            if (row.Store1Sales is not null || row.Store1Inv is not null)
            {
                entryMap[(product.Id, store1.Id)] = new ReportEntry
                {
                    WeeklyReportId = report.Id,
                    ProductId = product.Id,
                    StoreId = store1.Id,
                    CostPrice = row.Cost,
                    SalePrice = row.Price,
                    SalesQty = row.Store1Sales,
                    InventoryQty = row.Store1Inv
                };
            }

            if (row.Store2Sales is not null || row.Store2Inv is not null)
            {
                entryMap[(product.Id, store2.Id)] = new ReportEntry
                {
                    WeeklyReportId = report.Id,
                    ProductId = product.Id,
                    StoreId = store2.Id,
                    CostPrice = row.Cost,
                    SalePrice = row.Price,
                    SalesQty = row.Store2Sales,
                    InventoryQty = row.Store2Inv
                };
            }
        }

        _db.ReportEntries.AddRange(entryMap.Values);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new NebimExcelImportResult
        {
            Report = report,
            ImportedSkuCount = parsedRows.Count,
            TotalSalesQty = totalSales,
            TotalInventoryQty = totalInv,
            TotalRevenue = report.TotalRevenue
        };
    }

    /// <summary>
    /// Excel/CSV formula injection koruması (=, +, -, @, \t, \r ile başlayan hücreleri etkisizleştirir).
    /// </summary>
    public static string SanitizeExcelCell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var first = value[0];
        if (first is '=' or '+' or '-' or '@' or '\t' or '\r')
            return "'" + value;
        return value;
    }

    private async Task<Store> GetOrCreateStoreAsync(string code, string name, string colorHex, CancellationToken ct)
    {
        var existing = await _db.Stores.FirstOrDefaultAsync(s => s.Code == code, ct);
        if (existing is not null) return existing;

        var shortName = Regex.Replace(name, @"mağazası|magazasi", "", RegexOptions.IgnoreCase).Trim();
        var store = new Store
        {
            Code = code,
            Name = name,
            ShortName = string.IsNullOrWhiteSpace(shortName) ? code : shortName,
            ColorHex = colorHex,
            IsActive = true
        };
        _db.Stores.Add(store);
        await _db.SaveChangesAsync(ct);
        return store;
    }

    private static string DetectBrand(string productName, HashSet<string> knownBrands)
    {
        var upper = NormalizeTr(productName);
        foreach (var multi in KnownMultiWordBrands)
        {
            var mUp = NormalizeTr(multi);
            if (upper.StartsWith(mUp + " ", StringComparison.Ordinal) || upper == mUp)
                return multi;
        }
        foreach (var kb in knownBrands)
        {
            var kUp = NormalizeTr(kb);
            if (upper.StartsWith(kUp + " ", StringComparison.Ordinal))
                return kb;
        }
        var first = upper.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return string.IsNullOrWhiteSpace(first) ? "DİĞER" : first;
    }

    private static decimal? ReadDecimalOrNull(IXLCell cell)
    {
        if (cell.IsEmpty()) return null;
        if (cell.DataType == XLDataType.Number) return Convert.ToDecimal(cell.GetDouble());
        var str = cell.GetFormattedString().Trim();
        if (string.IsNullOrEmpty(str)) return null;
        if (decimal.TryParse(str, NumberStyles.Any, TrCulture, out var trVal)) return trVal;
        if (decimal.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var invVal)) return invVal;
        return null;
    }

    private static int? ReadIntOrNull(IXLCell cell)
    {
        var dec = ReadDecimalOrNull(cell);
        return dec is null ? null : (int)Math.Round(dec.Value);
    }

    private static int GuessPeriodDays(string fileName)
    {
        var match = Regex.Match(fileName, @"(\d+)\s*g[uü]n", RegexOptions.IgnoreCase);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var d) && d is >= 1 and <= 365)
            return d;
        return 7;
    }

    private static string CleanText(string? val, string fallback)
        => string.IsNullOrWhiteSpace(val) ? fallback : CollapseSpaces(val);

    private static string CollapseSpaces(string value)
        => Regex.Replace(value.Trim(), @"\s+", " ");

    private static string NormalizeTr(string? value)
        => CollapseSpaces(value ?? string.Empty).ToUpper(TrCulture);

    private sealed record ParsedRow(
        string Brand,
        string Name,
        decimal Cost,
        decimal Price,
        int? Store1Sales,
        int? Store1Inv,
        int? Store2Sales,
        int? Store2Inv);
}
