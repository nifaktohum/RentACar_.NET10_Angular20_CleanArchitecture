using Domain.Entities.Rentals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Rentals;

public sealed class RentalConfiguration : IEntityTypeConfiguration<Rental>
{
  public void Configure(EntityTypeBuilder<Rental> builder)
  {
    builder.ToTable("Rentals");

    // ==================== PRIMARY KEY ====================
    builder.HasKey(x => x.Id);

    builder.Property(x => x.Id)
        .HasColumnName("Id")
        .HasColumnOrder(0);

    // ==================== KİMLİK ====================
    builder.Property(x => x.RentalNumber)
        .IsRequired()
        .HasMaxLength(30)
        .HasColumnName("RentalNumber")
        .HasColumnOrder(1);

    // ==================== İLİŞKİLER (FK) ====================
    builder.Property(x => x.CustomerId)
        .IsRequired()
        .HasColumnName("CustomerId")
        .HasColumnOrder(2);

    builder.Property(x => x.VehicleId)
        .IsRequired()
        .HasColumnName("VehicleId")
        .HasColumnOrder(3);

    builder.Property(x => x.PickupBranchId)
        .IsRequired()
        .HasColumnName("PickupBranchId")
        .HasColumnOrder(4);

    builder.Property(x => x.ReturnBranchId)
        .HasColumnName("ReturnBranchId")
        .HasColumnOrder(5);

    // ==================== TARİHLER ====================
    builder.Property(x => x.StartDate)
        .IsRequired()
        .HasColumnName("StartDate")
        .HasColumnOrder(6);

    builder.Property(x => x.EndDate)
        .IsRequired()
        .HasColumnName("EndDate")
        .HasColumnOrder(7);

    builder.Property(x => x.TotalDays)
        .IsRequired()
        .HasColumnName("TotalDays")
        .HasColumnOrder(8);

    builder.Property(x => x.ActualPickupAt)
        .HasColumnName("ActualPickupAt")
        .HasColumnOrder(9);

    builder.Property(x => x.ActualReturnAt)
        .HasColumnName("ActualReturnAt")
        .HasColumnOrder(10);

    builder.Property(x => x.ReturnKilometer)
        .HasColumnName("ReturnKilometer")
        .HasColumnOrder(11);

    // ==================== FİYATLANDIRMA ====================
    builder.Property(x => x.DailyPrice)
        .HasColumnType("decimal(18,2)")
        .HasColumnName("DailyPrice")
        .HasColumnOrder(12);

    builder.Property(x => x.TotalPrice)
        .HasColumnType("decimal(18,2)")
        .HasColumnName("TotalPrice")
        .HasColumnOrder(13);

    builder.Property(x => x.BillablePrice)
        .HasColumnType("decimal(18,2)")
        .HasColumnName("BillablePrice")
        .HasColumnOrder(14);

    // ==================== KORUMA PAKETİ (SNAPSHOT) ====================
    builder.Property(r => r.ProtectionPackageId)
        .HasColumnName("ProtectionPackageId")
        .HasColumnOrder(15);

    builder.Property(r => r.ProtectionDailyPrice)
        .HasPrecision(18, 2)
        .HasColumnName("ProtectionDailyPrice")
        .HasColumnOrder(16);

    builder.Property(r => r.ProtectionDeductibleAmount)
        .HasPrecision(18, 2)
        .HasColumnName("ProtectionDeductibleAmount")
        .HasColumnOrder(17);

    builder.Property(r => r.ProtectionTotalPrice)
        .IsRequired()
        .HasPrecision(18, 2)
        .HasDefaultValue(0m)
        .HasColumnName("ProtectionTotalPrice")
        .HasColumnOrder(18);

    // ==================== ÖDEME ====================
    builder.Property(x => x.FullPaymentPaid)
        .IsRequired()
        .HasColumnName("FullPaymentPaid")
        .HasColumnOrder(19);

    builder.Property(x => x.FullPaymentPaidAt)
        .HasColumnName("FullPaymentPaidAt")
        .HasColumnOrder(20);

    builder.Property(x => x.PaymentId)
        .HasMaxLength(100)
        .HasColumnName("PaymentId")
        .HasColumnOrder(21);

    // ==================== DURUM ====================
    builder.Property(x => x.Status)
        .HasConversion<int>()
        .IsRequired()
        .HasColumnName("Status")
        .HasColumnOrder(22);

    builder.Property(x => x.CancellationReason)
        .HasMaxLength(500)
        .HasColumnName("CancellationReason")
        .HasColumnOrder(23);

    builder.Property(x => x.CompletedAt)
        .HasColumnName("CompletedAt")
        .HasColumnOrder(24);

    builder.Property(x => x.CancelledAt)
        .HasColumnName("CancelledAt")
        .HasColumnOrder(25);

    // ==================== NOTLAR ====================
    builder.Property(x => x.Notes)
        .HasMaxLength(1000)
        .HasColumnName("Notes")
        .HasColumnOrder(26);

    builder.Property(x => x.AdminNotes)
        .HasMaxLength(1000)
        .HasColumnName("AdminNotes")
        .HasColumnOrder(27);

    // ==================== INDEXES ====================
    builder.HasIndex(x => x.ProtectionPackageId)
        .HasDatabaseName("IX_Rentals_ProtectionPackageId")
        .HasFilter("\"IsDeleted\" = false AND \"ProtectionPackageId\" IS NOT NULL");

    builder.HasIndex(x => x.RentalNumber)
        .IsUnique()
        .HasDatabaseName("IX_Rentals_RentalNumber");

    builder.HasIndex(x => new { x.VehicleId, x.Status, x.StartDate, x.EndDate })
        .HasDatabaseName("IX_Rentals_Vehicle_Status_Dates");

    builder.HasIndex(x => x.CustomerId)
        .HasDatabaseName("IX_Rentals_CustomerId");

    // ==================== RELATIONSHIPS ====================
    builder.HasOne(x => x.Customer)
        .WithMany()
        .HasForeignKey(x => x.CustomerId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(x => x.Vehicle)
        .WithMany()
        .HasForeignKey(x => x.VehicleId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(x => x.PickupBranch)
        .WithMany()
        .HasForeignKey(x => x.PickupBranchId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(x => x.ReturnBranch)
        .WithMany()
        .HasForeignKey(x => x.ReturnBranchId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(r => r.ProtectionPackage)
        .WithMany()
        .HasForeignKey(r => r.ProtectionPackageId)
        .OnDelete(DeleteBehavior.Restrict)
        .IsRequired(false);

    builder.HasMany(x => x.Extras)
        .WithOne()
        .HasForeignKey(e => e.RentalId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Cascade);

    builder.Navigation(x => x.Extras)
        .UsePropertyAccessMode(PropertyAccessMode.Field);
  }
}