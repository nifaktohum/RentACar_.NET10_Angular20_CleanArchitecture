using Application.Common.Extensions;
using Domain.Entities.Rentals;
using Domain.Entities.Reservations.Enum;
using Domain.Repositories;
using Domain.Specifications;
using GenericRepository;
using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class RentalRepository : Repository<Rental, AppDbContext>, IRentalRepository
{
  private readonly AppDbContext _context;
  public RentalRepository(AppDbContext context) : base(context)
  {
    _context = context;
  }

  public async Task<int> CountAsync(BaseSpecification<Rental> spec, CancellationToken cancellationToken = default)
  {
    var query = _context.Rentals.AsQueryable();

    if (spec.Criteria != null)
      query = query.Where(spec.Criteria);

    return await query.CountAsync(cancellationToken);
  }

  public async Task<List<Rental>> GetAsync(BaseSpecification<Rental> spec, CancellationToken cancellationToken = default)
  {
    return await _context.Rentals.ApplySpecification(spec).ToListAsync(cancellationToken);
  }

  public async Task<Rental?> GetFirstAsync(BaseSpecification<Rental> spec, CancellationToken cancellationToken = default)
  {
    return await _context.Rentals.ApplySpecification(spec).FirstOrDefaultAsync(cancellationToken);
  }

  public async Task<List<Rental>> GetOverdueActiveRentalsAsync(DateTimeOffset now, CancellationToken token)
  {
    return await _context.Rentals
        .Where(r => r.Status == RentalStatus.Active
                    && r.EndDate < now
                    && !r.Inspections.Any(i => i.Type == InspectionType.Return))
        .ToListAsync(token);
  }

  public async Task<Rental?> GetRentalWithDetailsAsync(Guid id, CancellationToken token)
  {
    return await _context.Rentals
        .AsSplitQuery()
        .Include(r => r.Customer)
        .Include(r => r.Vehicle)
        .Include(r => r.PickupBranch)
        .Include(r => r.ReturnBranch)
        .Include(r => r.ProtectionPackage)
        .Include("Extras.Extra")
        .Include(r => r.Inspections)
            .ThenInclude(i => i.Damages)
        .Include(r => r.Inspections)
            .ThenInclude(i => i.Photos)
        .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, token);
  }
}
