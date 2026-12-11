using Domain.Entities.Rentals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Rentals;

public sealed class RentalSequenceConfiguration : IEntityTypeConfiguration<RentalSequence>
{
  public void Configure(EntityTypeBuilder<RentalSequence> builder)
  {
    builder.ToTable("RentalSequences");

    builder.HasKey(x => x.Year);

    builder.Property(x => x.Year)
        .ValueGeneratedNever()  
        .IsRequired();

    builder.Property(x => x.LastNumber)
        .IsRequired();          
  }
}