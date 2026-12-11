using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Specifications;
using Domain.Entities.Reservations;
using Domain.Entities.Reservations.Enum;
using Domain.Entities.Vehicles;
using Domain.Specifications;
using LinqKit;

namespace Application.Features.Dashboard.Specifications;

public sealed class RecentReservationsSpecification : BaseSpecification<Reservation>
{
  public RecentReservationsSpecification(DashboardSpecParams specParams)
      : base(r => !r.IsDeleted)
  {
    AddInclude(r => r.Customer);
    AddInclude(r => r.Vehicle);

    // Sıralama: varsayılan CreatedAt DESC
    if (specParams.Sort?.Contains("createdat") == true || string.IsNullOrWhiteSpace(specParams.Sort))
      ApplyOrderByDescending(r => r.CreatedAt);
    else if (specParams.Sort?.Contains("totalprice") == true)
      ApplyOrderByDescending(r => r.TotalPrice);

    // Sayfalama: DashboardSpecParams'tan gelen PageNumber/PageSize
    this.ApplyPaging(specParams ?? new DashboardSpecParams());
  }
}

public sealed class UpcomingReturnsSpecification : BaseSpecification<Reservation>
{
  public UpcomingReturnsSpecification(DateTimeOffset now, DateTimeOffset threshold, DashboardSpecParams specParams)
      : base(r => !r.IsDeleted
                  && r.Status == ReservationStatus.Active
                  && r.PlannedEndDate >= now
                  && r.PlannedEndDate <= threshold)
  {
    AddInclude(r => r.Customer);
    AddInclude(r => r.Vehicle);

    ApplyOrderBy(r => r.PlannedEndDate);
    this.ApplyPaging(specParams ?? new DashboardSpecParams());
  }
}

public sealed class VehicleStatusDistributionSpecification : BaseSpecification<Vehicle>
{
  public VehicleStatusDistributionSpecification(DashboardSpecParams specParams)
      : base(BuildCriteria(specParams))
  {
    // Include gerekmez (sadece Status ve IsActive lazım)
  }

  private static Expression<Func<Vehicle, bool>> BuildCriteria(DashboardSpecParams specParams)
  {
    var filter = PredicateBuilder.New<Vehicle>(v => !v.IsDeleted);

    // IncludeInactive false ise sadece aktif araçlar
    if (specParams.IncludeInactive != true)
      filter = filter.And(v => v.IsActive);

    return filter;
  }
}