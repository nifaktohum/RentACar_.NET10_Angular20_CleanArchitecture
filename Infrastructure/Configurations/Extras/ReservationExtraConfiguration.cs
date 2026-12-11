using Domain.Entities.Extras;
using Domain.Entities.Extras.Enum;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Extras;

public sealed class ReservationExtraConfiguration : IEntityTypeConfiguration<ReservationExtra>
{
  public void Configure(EntityTypeBuilder<ReservationExtra> builder)
  {
    // ==================== TABLE ====================
    builder.ToTable("ReservationExtras");

    // ==================== PRIMARY KEY ====================
    builder.HasKey(re => re.Id);

    builder.Property(re => re.Id)
        .HasColumnName("Id")
        .HasColumnOrder(0);

    // ==================== FK ====================
    builder.Property(re => re.ReservationId)
        .IsRequired()
        .HasColumnName("ReservationId")
        .HasColumnOrder(1);

    builder.Property(re => re.ExtraId)
        .IsRequired()
        .HasColumnName("ExtraId")
        .HasColumnOrder(2);

    // ==================== FİYATLANDIRMA ====================
    builder.Property(re => re.UnitPrice)
        .IsRequired()
        .HasPrecision(18, 2)
        .HasColumnName("UnitPrice")
        .HasColumnOrder(3);

    builder.Property(re => re.Quantity)
        .IsRequired()
        .HasDefaultValue(1)
        .HasColumnName("Quantity")
        .HasColumnOrder(4);

    builder.Property(re => re.RentalDayCount)
        .IsRequired()
        .HasDefaultValue(1)
        .HasColumnName("RentalDayCount")
        .HasColumnOrder(5);

    builder.Property(re => re.PriceType)
        .IsRequired()
        .HasDefaultValue(PriceType.Daily)
        .HasColumnName("PriceType")
        .HasColumnOrder(6);

    builder.Property(re => re.TotalPrice)
        .IsRequired()
        .HasPrecision(18, 2)
        .HasColumnName("TotalPrice")
        .HasColumnOrder(7);

    // ==================== RELATIONSHIPS ====================
    builder.HasOne(re => re.Extra)
        .WithMany() // ReservationExtra için Extra'da koleksiyon yoksa (veya varsa e.Extras)
        .HasForeignKey(re => re.ExtraId)
        .OnDelete(DeleteBehavior.Restrict)
        .IsRequired();

    // ==================== INDEXES ====================
    builder.HasIndex(re => re.ReservationId)
        .HasDatabaseName("IX_ReservationExtras_ReservationId");

    builder.HasIndex(re => re.ExtraId)
        .HasDatabaseName("IX_ReservationExtras_ExtraId");

    builder.HasIndex("ReservationId", "ExtraId")
        .IsUnique()
        .HasDatabaseName("IX_ReservationExtras_Reservation_Extra")
        .HasFilter("\"IsDeleted\" = false");
  }
}