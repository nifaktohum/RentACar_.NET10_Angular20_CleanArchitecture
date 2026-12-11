using Application.Services;
using Domain.Entities.Rentals;
using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public sealed class RentalNumberGenerator(AppDbContext _context) : IRentalNumberGenerator
{
  public async Task<string> GenerateAsync(CancellationToken cancellationToken = default)
  {
    var year = DateTime.UtcNow.Year;
    var sequence = await _context.RentalSequences
        .FirstOrDefaultAsync(x => x.Year == year, cancellationToken);

    if (sequence == null)
    {
      sequence = new RentalSequence(year);
      _context.RentalSequences.Add(sequence);
    }

    var nextNumber = sequence.GetNextNumber();
    await _context.SaveChangesAsync(cancellationToken);

    return $"RNT-{year}-{nextNumber:D5}"; // Örn: RNT-2026-00001
  }
}
