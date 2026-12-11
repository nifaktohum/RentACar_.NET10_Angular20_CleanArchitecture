using Application.Common.Extensions;
using Domain.Entities.Reservations;
using Domain.Repositories;
using Domain.Specifications;
using GenericRepository;
using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class ReservationRepository : Repository<Reservation, AppDbContext>, IReservationRepository
{
  private readonly AppDbContext _context;
  public ReservationRepository(AppDbContext context) : base(context)
  {
    _context = context;
  }

  public async Task<Reservation?> GetFirstAsync(BaseSpecification<Reservation> spec, CancellationToken cancellationToken = default)
  {
    return await _context.Reservations.ApplySpecification(spec).FirstOrDefaultAsync(cancellationToken);
  }

  public async Task<List<Reservation>> GetAsync(BaseSpecification<Reservation> spec, CancellationToken cancellationToken = default)
  {
    return await _context.Reservations.ApplySpecification(spec).ToListAsync(cancellationToken);
  }

  public async Task<int> CountAsync(BaseSpecification<Reservation> spec, CancellationToken cancellationToken = default)
  {
    // ⭐ Paging ve Ordering uygulanmaz, sadece Criteria + Includes
    var query = _context.Reservations.AsQueryable();

    if (spec.Criteria != null)
      query = query.Where(spec.Criteria);

    return await query.CountAsync(cancellationToken);
  }

  public async Task<Reservation?> GetReservationWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
  {
    return await _context.Reservations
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
    .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);

    // return await _context.Reservations
    //     .Include(r => r.Customer)
    //     .Include(r => r.Vehicle)
    //     .Include(r => r.PickupBranch)
    //     .Include(r => r.ReturnBranch)
    //     .Include(r => r.ProtectionPackage)
    //     .Include("Extras.Extra")
    //     .Include(r => r.Inspections)
    //         .ThenInclude(i => i.Damages)
    //     .Include(r => r.Inspections)
    //         .ThenInclude(i => i.Photos)
    //     .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
  }
}
