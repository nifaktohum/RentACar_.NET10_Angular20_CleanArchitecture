using Domain.Entities.Rentals;
using Domain.Specifications;
using GenericRepository;

namespace Domain.Repositories;

public interface IRentalRepository : IRepository<Rental>
{
  // ⭐ Specification ile tek kayıt getirme
  Task<Rental?> GetFirstAsync(BaseSpecification<Rental> spec, CancellationToken cancellationToken = default);

  // ⭐ Specification ile liste getirme
  Task<List<Rental>> GetAsync(BaseSpecification<Rental> spec, CancellationToken cancellationToken = default);

  // ⭐ Specification ile sayma
  Task<int> CountAsync(BaseSpecification<Rental> spec, CancellationToken cancellationToken = default);

  // ⭐ Kiralama detayı için (Extras ile birlikte) - İleride lazım olacak
  Task<Rental?> GetRentalWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);

  Task<List<Rental>> GetOverdueActiveRentalsAsync(DateTimeOffset now, CancellationToken token);
}