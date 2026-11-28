using Microsoft.EntityFrameworkCore;
using QTKD.Api.Entities;

namespace QTKD.Api.Data;

public class QtkdDbContext(DbContextOptions<QtkdDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PriceItem> PriceItems => Set<PriceItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(200).IsRequired();
            entity.Property(c => c.TaxCode).HasMaxLength(50);
            entity.Property(c => c.Email).HasMaxLength(200);
            entity.Property(c => c.Phone).HasMaxLength(50);
            entity.Property(c => c.Address).HasMaxLength(500);
            entity.Property(c => c.Status).HasMaxLength(50).IsRequired();
            entity.Property(c => c.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasData(
                new Customer
                {
                    Id = 1,
                    Name = "Công ty TNHH Hoàng Hà",
                    TaxCode = "0101234567",
                    Email = "contact@hoangha.vn",
                    Phone = "0243888999",
                    Address = "123 Cầu Giấy, Hà Nội",
                    Status = "Active",
                    CreatedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Customer
                {
                    Id = 2,
                    Name = "Công ty Cổ phần Thành Công",
                    TaxCode = "0309876543",
                    Email = "info@thanhcong.vn",
                    Phone = "0283777666",
                    Address = "456 Nguyễn Huệ, TP.HCM",
                    Status = "Active",
                    CreatedAt = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc)
                });
        });

        modelBuilder.Entity<Contract>(entity =>
        {
            entity.ToTable("contracts");
            entity.HasKey(c => c.Id);
            entity.HasIndex(c => c.ContractNo).IsUnique();
            entity.Property(c => c.ContractNo).HasMaxLength(50).IsRequired();
            entity.Property(c => c.Status).HasMaxLength(50).IsRequired();
            entity.Property(c => c.ContentSummary).HasMaxLength(2000);
            entity.Property(c => c.AttachmentPath).HasMaxLength(500);
            entity.Property(c => c.TotalValue).HasPrecision(18, 2);
            entity.Property(c => c.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(c => c.Customer)
                .WithMany(cust => cust.Contracts)
                .HasForeignKey(c => c.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasData(
                new Contract
                {
                    Id = 1,
                    ContractNo = "HD-2026-001",
                    CustomerId = 1,
                    StartDate = new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
                    EndDate = new DateTime(2027, 11, 10, 0, 0, 0, DateTimeKind.Utc),
                    Status = "Draft",
                    ContentSummary = "Hợp đồng cung cấp dịch vụ phần mềm QTKD năm 2026",
                    AttachmentPath = "/docs/contracts/hd-2026-001-draft.pdf",
                    TotalValue = 150000000m,
                    CreatedAt = new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc),
                    SubmittedAt = null
                });
        });

        modelBuilder.Entity<PriceList>(entity =>
        {
            entity.ToTable("price_lists");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();

            entity.HasData(
                new PriceList
                {
                    Id = 1,
                    Name = "Bảng giá dịch vụ chuẩn 2026",
                    EffectiveDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    IsActive = true
                });
        });

        modelBuilder.Entity<PriceItem>(entity =>
        {
            entity.ToTable("price_items");
            entity.HasKey(i => i.Id);
            entity.HasIndex(i => new { i.PriceListId, i.ServiceCode }).IsUnique();
            entity.Property(i => i.ServiceCode).HasMaxLength(50).IsRequired();
            entity.Property(i => i.ServiceName).HasMaxLength(200).IsRequired();
            entity.Property(i => i.UnitPrice).HasPrecision(18, 2);
            entity.Property(i => i.Unit).HasMaxLength(50).IsRequired();

            entity.HasOne(i => i.PriceList)
                .WithMany(p => p.Items)
                .HasForeignKey(i => i.PriceListId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasData(
                new PriceItem
                {
                    Id = 1,
                    PriceListId = 1,
                    ServiceCode = "SRV-WEB-01",
                    ServiceName = "Triển khai cổng thông tin Web",
                    UnitPrice = 50000000m,
                    Unit = "Gói"
                },
                new PriceItem
                {
                    Id = 2,
                    PriceListId = 1,
                    ServiceCode = "SRV-MAINT-01",
                    ServiceName = "Bảo trì và hỗ trợ kỹ thuật hàng năm",
                    UnitPrice = 15000000m,
                    Unit = "Năm"
                });
        });
    }
}
