using Domain.Entities.Reservations.Form;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Reservations.Form;

public sealed class VehicleInspectionConfiguration : IEntityTypeConfiguration<VehicleInspection>
{
  public void Configure(EntityTypeBuilder<VehicleInspection> builder)
  {
    builder.ToTable("VehicleInspections");

    builder.HasKey(x => x.Id);

    builder.Property(x => x.Id)
        .HasColumnName("Id")
        .HasColumnOrder(0);

    // ReservationId nullable olduğu için IsRequired kaldırıldı
    builder.Property(x => x.ReservationId)
        .HasColumnName("ReservationId")
        .HasColumnOrder(1);

    // RentalId property tanımı
    builder.Property(x => x.RentalId)
        .HasColumnName("RentalId")
        .HasColumnOrder(2);

    builder.Property(x => x.Type)
        .IsRequired()
        .HasConversion<int>()
        .HasColumnName("Type")
        .HasColumnOrder(3);

    builder.Property(x => x.Kilometer)
        .IsRequired()
        .HasColumnName("Kilometer")
        .HasColumnOrder(4);

    builder.Property(x => x.FuelLevel)
        .IsRequired()
        .HasColumnName("FuelLevel")
        .HasColumnOrder(5);

    builder.Property(x => x.Notes)
        .HasMaxLength(2000)
        .HasColumnName("Notes")
        .HasColumnOrder(6);

    builder.Property(x => x.CustomerSignatureBase64)
        .HasColumnType("text")
        .HasColumnName("CustomerSignatureBase64")
        .HasColumnOrder(7);

    builder.Property(x => x.VideoUrl)
        .HasMaxLength(500)
        .HasColumnName("VideoUrl")
        .HasColumnOrder(8);

    // ==================== RELATIONSHIPS ====================

    // Rezervasyon ile ilişki (Nullable)
    builder.HasOne(x => x.Reservation)
        .WithMany(r => r.Inspections)
        .HasForeignKey(x => x.ReservationId)
        .OnDelete(DeleteBehavior.Cascade)
        .IsRequired(false);

    // Rental ile ilişki (Nullable)
    builder.HasOne(x => x.Rental)
        .WithMany(r => r.Inspections)
        .HasForeignKey(x => x.RentalId)
        .OnDelete(DeleteBehavior.Cascade)
        .IsRequired(false);

    // Hasarlar ile ilişki
    builder.HasMany(x => x.Damages)
        .WithOne(d => d.VehicleInspection)
        .HasForeignKey(d => d.VehicleInspectionId)
        .OnDelete(DeleteBehavior.Cascade);

    // Fotoğraflar ile ilişki
    builder.HasMany(x => x.Photos)
        .WithOne(p => p.VehicleInspection)
        .HasForeignKey(p => p.VehicleInspectionId)
        .OnDelete(DeleteBehavior.Cascade);

    builder.Navigation(x => x.Damages).UsePropertyAccessMode(PropertyAccessMode.Field);
    builder.Navigation(x => x.Photos).UsePropertyAccessMode(PropertyAccessMode.Field);

    // ==================== INDEXES ====================

    builder.HasIndex(x => new { x.ReservationId, x.Type })
        .IsUnique()
        .HasDatabaseName("IX_VehicleInspections_ReservationId_Type")
        .HasFilter("\"IsDeleted\" = false AND \"ReservationId\" IS NOT NULL");

    builder.HasIndex(x => new { x.RentalId, x.Type })
        .IsUnique()
        .HasDatabaseName("IX_VehicleInspections_RentalId_Type")
        .HasFilter("\"IsDeleted\" = false AND \"RentalId\" IS NOT NULL");
  }
}