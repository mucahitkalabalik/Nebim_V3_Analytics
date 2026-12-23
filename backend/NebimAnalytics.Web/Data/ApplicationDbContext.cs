using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NebimAnalytics.Web.Models;

namespace NebimAnalytics.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<WeeklyReport> WeeklyReports => Set<WeeklyReport>();
    public DbSet<ReportEntry> ReportEntries => Set<ReportEntry>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            e.Property(x => x.AllowedStoreCode).HasMaxLength(20);
        });

        builder.Entity<Store>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(20).IsRequired();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.ShortName).HasMaxLength(60).IsRequired();
            e.Property(x => x.ColorHex).HasMaxLength(16).IsRequired();
        });

        builder.Entity<Brand>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
        });

        builder.Entity<Product>(e =>
        {
            e.HasIndex(x => new { x.BrandId, x.Name }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(220).IsRequired();
            e.HasOne(x => x.Brand)
                .WithMany(b => b.Products)
                .HasForeignKey(x => x.BrandId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WeeklyReport>(e =>
        {
            e.HasIndex(x => x.FileHashSha256).IsUnique();
            e.HasIndex(x => x.WeekStartDate);
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.FileName).HasMaxLength(200).IsRequired();
            e.Property(x => x.FileHashSha256).HasMaxLength(64).IsRequired();
            e.Property(x => x.TotalRevenue).HasColumnType("decimal(18,2)");
            e.Property(x => x.Notes).HasMaxLength(400);
            e.HasOne(x => x.UploadedByUser)
                .WithMany()
                .HasForeignKey(x => x.UploadedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ReportEntry>(e =>
        {
            e.HasIndex(x => new { x.WeeklyReportId, x.ProductId, x.StoreId }).IsUnique();
            e.HasIndex(x => new { x.WeeklyReportId, x.StoreId });
            e.Property(x => x.CostPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.SalePrice).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.WeeklyReport)
                .WithMany(w => w.Entries)
                .HasForeignKey(x => x.WeeklyReportId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Product)
                .WithMany(p => p.ReportEntries)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Store)
                .WithMany(s => s.ReportEntries)
                .HasForeignKey(x => x.StoreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.Action);
            e.Property(x => x.UserEmail).HasMaxLength(160);
            e.Property(x => x.Action).HasMaxLength(80).IsRequired();
            e.Property(x => x.Target).HasMaxLength(200);
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.Property(x => x.Details).HasMaxLength(500);
        });
    }
}
