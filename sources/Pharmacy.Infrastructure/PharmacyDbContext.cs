namespace Pharmacy.Infrastructure;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Domain;

/// <summary>Контекст хранения товаров, партий, броней и выдач.</summary>
public sealed class PharmacyDbContext(DbContextOptions<PharmacyDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Product> Products => this.Set<Product>();
    public DbSet<ProductImage> ProductImages => this.Set<ProductImage>();
    public DbSet<StockBatch> Batches => this.Set<StockBatch>();
    public DbSet<Reservation> Reservations => this.Set<Reservation>();
    public DbSet<Allocation> Allocations => this.Set<Allocation>();
    public DbSet<DispenseRecord> Dispenses => this.Set<DispenseRecord>();
    public DbSet<StockAdjustment> StockAdjustments => this.Set<StockAdjustment>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        var product = builder.Entity<Product>();
        product.Property(item => item.Name).HasMaxLength(160).IsRequired();
        product.Property(item => item.Category).HasMaxLength(80).IsRequired();
        product.Property(item => item.Form).HasMaxLength(120).IsRequired();
        product.Property(item => item.Description).HasMaxLength(1200).IsRequired();
        product.Property(item => item.PhotoKey).HasMaxLength(40);
        var image = builder.Entity<ProductImage>();
        image.HasKey(item => item.ProductId);
        image.Property(item => item.ProductId).ValueGeneratedNever();
        image.Property(item => item.Data).IsRequired();
        image.HasOne(item => item.Product).WithOne().HasForeignKey<ProductImage>(item => item.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        var batch = builder.Entity<StockBatch>();
        batch.Property(item => item.Series).HasMaxLength(80).IsRequired();
        batch.Property(item => item.Version).IsConcurrencyToken();
        batch.Ignore(item => item.Available);
        batch.HasIndex(item => new { item.ProductId, item.Series }).IsUnique();
        batch.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        batch.ToTable(table => table.HasCheckConstraint("CK_Batches_Quantity", "\"Quantity\" >= 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"Quantity\""));
        var reservation = builder.Entity<Reservation>();
        reservation.Property(item => item.CustomerName).HasMaxLength(120).IsRequired();
        reservation.Property(item => item.Phone).HasMaxLength(32).IsRequired();
        reservation.Property(item => item.TrackingCode).HasMaxLength(32);
        reservation.HasIndex(item => item.TrackingCode).IsUnique();
        reservation.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        reservation.Property(item => item.Version).IsConcurrencyToken();
        reservation.Ignore(item => item.TotalKopecks);
        reservation.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        var allocation = builder.Entity<Allocation>();
        allocation.HasOne<Reservation>().WithMany().HasForeignKey(item => item.ReservationId).OnDelete(DeleteBehavior.Restrict);
        allocation.HasOne<StockBatch>().WithMany().HasForeignKey(item => item.BatchId).OnDelete(DeleteBehavior.Restrict);
        allocation.HasIndex(item => new { item.ReservationId, item.BatchId }).IsUnique();
        var dispense = builder.Entity<DispenseRecord>();
        dispense.HasOne<Reservation>().WithMany().HasForeignKey(item => item.ReservationId).OnDelete(DeleteBehavior.Restrict);
        dispense.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        dispense.HasIndex(item => item.ReservationId).IsUnique();
        var adjustment = builder.Entity<StockAdjustment>();
        adjustment.Property(item => item.Reason).HasMaxLength(300).IsRequired();
        adjustment.HasOne<StockBatch>().WithMany().HasForeignKey(item => item.BatchId).OnDelete(DeleteBehavior.Restrict);
        adjustment.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}
