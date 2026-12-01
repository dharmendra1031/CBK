using CBK.Data.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CBK.Data.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, AppRole, long>(options)
{
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<BranchDepartment> BranchDepartments => Set<BranchDepartment>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<OpeningStock> OpeningStocks => Set<OpeningStock>();
    public DbSet<OpeningStockDetail> OpeningStockDetails => Set<OpeningStockDetail>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderDetail> PurchaseOrderDetails => Set<PurchaseOrderDetail>();
    public DbSet<Receiving> Receivings => Set<Receiving>();
    public DbSet<ReceivingDetail> ReceivingDetails => Set<ReceivingDetail>();
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferDetail> StockTransferDetails => Set<StockTransferDetail>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockAdjustmentDetail> StockAdjustmentDetails => Set<StockAdjustmentDetail>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Location>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Ignore(x => x.Code);
            entity.Property(x => x.EnglishName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(150).IsRequired();

        });

        builder.Entity<Department>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Code).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.EnglishName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(150).IsRequired();
        });

        builder.Entity<BranchDepartment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.HasAlternateKey(x => new { x.Id, x.LocationId });
            entity.HasIndex(x => new { x.DepartmentId, x.LocationId }).IsUnique();
            entity.HasOne(x => x.Department).WithMany(x => x.BranchDepartments)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Location).WithMany()
                .HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Supplier>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Ignore(x => x.Code);
            entity.Property(x => x.EnglishName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Mobile).HasMaxLength(30);
            entity.Property(x => x.Email).HasMaxLength(254);
        });

        builder.Entity<Category>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Code).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.EnglishName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(150).IsRequired();
        });

        builder.Entity<Brand>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Code).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.EnglishName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(150).IsRequired();
        });

        builder.Entity<Unit>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Code).HasMaxLength(10).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Name).HasMaxLength(50).IsRequired();
        });

        builder.Entity<Item>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.EnglishName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(200);
            entity.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        });


        builder.Entity<OpeningStock>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.HasOne(x => x.MainLocation).WithMany().HasForeignKey(x => x.MainLocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne(x => x.OpeningStock).HasForeignKey(x => x.OpeningStockId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<OpeningStockDetail>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.ItemCode).HasMaxLength(40);
            entity.Property(x => x.ItemName).HasMaxLength(200);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Cost).HasPrecision(18, 3);
            entity.Property(x => x.Sale).HasPrecision(18, 3);
            entity.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PurchaseOrder>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.PoNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.DocumentKey).HasMaxLength(32);
            entity.Property(x => x.DocumentName).HasMaxLength(255);
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.HasIndex(x => x.PoNumber).IsUnique();
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne(x => x.PurchaseOrder).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PurchaseOrderDetail>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Cost).HasPrecision(18, 3);
            entity.Property(x => x.Sale).HasPrecision(18, 3);
            entity.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Receiving>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.Property(x => x.IsPosted).HasDefaultValue(false);
            entity.HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne(x => x.Receiving).HasForeignKey(x => x.ReceivingId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ReceivingDetail>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Cost).HasPrecision(18, 3);
            entity.Property(x => x.Sale).HasPrecision(18, 3);
            entity.HasOne(x => x.PurchaseOrderDetail).WithMany().HasForeignKey(x => x.PurchaseOrderDetailId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Stock>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.LocationId, x.ItemId, x.BranchDepartmentId }).IsUnique().HasFilter(null);
            entity.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.BranchDepartment).WithMany()
                .HasForeignKey(x => new { x.BranchDepartmentId, x.LocationId })
                .HasPrincipalKey(x => new { x.Id, x.LocationId }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockTransaction>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.MovementType).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => new { x.LocationId, x.ItemId, x.PostedAt });
            entity.HasIndex(x => new { x.MovementType, x.SourceId, x.LocationId }).IsUnique();
            entity.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.BranchDepartment).WithMany()
                .HasForeignKey(x => new { x.BranchDepartmentId, x.LocationId })
                .HasPrincipalKey(x => new { x.Id, x.LocationId }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockTransfer>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.Property(x => x.ReviewRemarks).HasMaxLength(500);
            entity.HasIndex(x => new { x.Status, x.RequestedAt });
            entity.HasOne(x => x.FromLocation).WithMany().HasForeignKey(x => x.FromLocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ToLocation).WithMany().HasForeignKey(x => x.ToLocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne(x => x.StockTransfer).HasForeignKey(x => x.StockTransferId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.BranchDepartment).WithMany()
                .HasForeignKey(x => new { x.BranchDepartmentId, x.ToLocationId })
                .HasPrincipalKey(x => new { x.Id, x.LocationId }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockTransferDetail>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockAdjustment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.Reason).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.Property(x => x.ReviewRemarks).HasMaxLength(500);
            entity.HasIndex(x => new { x.Status, x.RequestedAt });
            entity.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne(x => x.StockAdjustment)
                .HasForeignKey(x => x.StockAdjustmentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.BranchDepartment).WithMany()
                .HasForeignKey(x => new { x.BranchDepartmentId, x.LocationId })
                .HasPrincipalKey(x => new { x.Id, x.LocationId }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockAdjustmentDetail>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedOnAdd();
            entity.Property(x => x.SystemQuantity).HasPrecision(18, 3);
            entity.Property(x => x.CountedQuantity).HasPrecision(18, 3);
            entity.HasIndex(x => new { x.StockAdjustmentId, x.ItemId }).IsUnique();
            entity.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
