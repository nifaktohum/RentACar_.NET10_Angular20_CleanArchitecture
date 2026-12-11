using Domain.Entities.Reservations.Form;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Reservations.Form;

public sealed class VehicleDamageConfiguration : IEntityTypeConfiguration<VehicleDamage>
{
  public void Configure(EntityTypeBuilder<VehicleDamage> builder)
  {
    builder.ToTable("VehicleDamages");

    builder.HasKey(x => x.Id);

    builder.Property(x => x.Id)
        .HasColumnName("Id")
        .HasColumnOrder(0);

    builder.Property(x => x.VehicleInspectionId)
        .IsRequired()
        .HasColumnName("VehicleInspectionId")
        .HasColumnOrder(1);

    builder.Property(x => x.Location)
        .IsRequired()
        .HasMaxLength(100)
        .HasColumnName("Location")
        .HasColumnOrder(2);

    builder.Property(x => x.Severity)
        .IsRequired()
        .HasMaxLength(30)
        .HasColumnName("Severity")
        .HasColumnOrder(3);

    builder.Property(x => x.Description)
        .HasMaxLength(500)
        .HasColumnName("Description")
        .HasColumnOrder(4);

    builder.Property(x => x.PhotoUrl)
        .HasMaxLength(500)
        .HasColumnName("PhotoUrl")
        .HasColumnOrder(5);

    builder.Property(x => x.IsPreExisting)
        .IsRequired()
        .HasColumnName("IsPreExisting")
        .HasColumnOrder(6);

    builder.Property(x => x.EstimatedCost)
        .HasPrecision(18, 2)
        .HasColumnName("EstimatedCost")
        .HasColumnOrder(7);

    // ==================== RELATIONSHIPS ====================
    builder.HasOne(x => x.VehicleInspection)
        .WithMany(v => v.Damages)
        .HasForeignKey(x => x.VehicleInspectionId)
        .OnDelete(DeleteBehavior.Cascade);
  }
}