using Domain.Entities.Reservations.Form;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Reservations.Form;

public sealed class InspectionPhotoConfiguration : IEntityTypeConfiguration<InspectionPhoto>
{
  public void Configure(EntityTypeBuilder<InspectionPhoto> builder)
  {
    builder.ToTable("InspectionPhotos");

    builder.HasKey(x => x.Id);

    builder.Property(x => x.Id)
        .HasColumnName("Id")
        .HasColumnOrder(0);

    builder.Property(x => x.VehicleInspectionId)
        .IsRequired()
        .HasColumnName("VehicleInspectionId")
        .HasColumnOrder(1);

    builder.Property(x => x.Category)
        .IsRequired()
        .HasMaxLength(50)
        .HasColumnName("Category")
        .HasColumnOrder(2);

    builder.Property(x => x.PhotoUrl)
        .IsRequired()
        .HasMaxLength(500)
        .HasColumnName("PhotoUrl")
        .HasColumnOrder(3);

    builder.Property(x => x.Caption)
        .HasMaxLength(200)
        .HasColumnName("Caption")
        .HasColumnOrder(4);

    builder.Property(x => x.SortOrder)
        .IsRequired()
        .HasColumnName("SortOrder")
        .HasColumnOrder(5);

    // ==================== RELATIONSHIPS ====================
    builder.HasOne(x => x.VehicleInspection)
        .WithMany(v => v.Photos)
        .HasForeignKey(x => x.VehicleInspectionId)
        .OnDelete(DeleteBehavior.Cascade);

    // ==================== INDEXES ====================
    builder.HasIndex(x => new { x.VehicleInspectionId, x.Category })
        .HasDatabaseName("IX_InspectionPhotos_InspectionId_Category")
        .HasFilter("\"IsDeleted\" = false");
  }
}
