using System.Linq.Expressions;
using Application.Specifications;
using Domain.Entities.Rentals;
using LinqKit;

namespace Application.Common.Helpers.Filters;

public static class RentalFilterExtensions
{
  public static Expression<Func<Rental, bool>> BuildFilter(RentalSpecParams? specParams, bool includeAll = false)
  {
    // Başlangıç koşulu
    Expression<Func<Rental, bool>> filter = includeAll
        ? r => !r.IsDeleted
        : r => !r.IsDeleted && r.IsActive;

    if (specParams == null) return filter;

    if (specParams.CustomerId.HasValue)
      filter = filter.And(r => r.CustomerId == specParams.CustomerId.Value);

    if (specParams.VehicleId.HasValue)
      filter = filter.And(r => r.VehicleId == specParams.VehicleId.Value);

    if (specParams.PickupBranchId.HasValue)
      filter = filter.And(r => r.PickupBranchId == specParams.PickupBranchId.Value);

    if (specParams.Status.HasValue)
      filter = filter.And(r => r.Status == specParams.Status.Value);

    if (specParams.Statuses != null && specParams.Statuses.Count > 0)
    {
      var statuses = specParams.Statuses;
      filter = filter.And(r => statuses.Contains(r.Status));
    }

    if (specParams.StartDate.HasValue)
      filter = filter.And(r => r.StartDate >= specParams.StartDate.Value);

    if (specParams.EndDate.HasValue)
      filter = filter.And(r => r.EndDate <= specParams.EndDate.Value);

    if (specParams.IsActive.HasValue)
      filter = filter.And(r => r.IsActive == specParams.IsActive.Value);

    if (!string.IsNullOrWhiteSpace(specParams.RentalNumber))
    {
      var number = specParams.RentalNumber.ToLower();
      filter = filter.And(r => r.RentalNumber.ToLower() == number);
    }

    if (!string.IsNullOrWhiteSpace(specParams.SearchTerm))
    {
      var search = specParams.SearchTerm.ToLower();
      filter = filter.And(r =>
          r.RentalNumber.ToLower().Contains(search) ||
          (r.Customer.FirstName != null && r.Customer.FirstName.ToLower().Contains(search)) ||
          (r.Customer.LastName != null && r.Customer.LastName.ToLower().Contains(search)) ||
          (r.Customer.CompanyName != null && r.Customer.CompanyName.ToLower().Contains(search)) ||
          (r.Customer.PhoneNumber != null && r.Customer.PhoneNumber.Contains(search))
      );
    }

    return filter;
  }
}
