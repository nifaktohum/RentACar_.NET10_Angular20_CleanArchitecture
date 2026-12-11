using Domain.Entities.Rentals;
using Domain.Specifications;

namespace Application.Common.Helpers.Sorting;

public static class RentalSortingHelper
{
  public static void ApplyRentalSorting(this BaseSpecification<Rental> spec, string? sort)
  {
    switch (sort)
    {
      case "rentalnumberasc":
        spec.ApplyOrderBy(r => r.RentalNumber);
        break;
      case "rentalnumberdesc":
        spec.ApplyOrderByDescending(r => r.RentalNumber);
        break;
      case "customerfullnameasc":
        spec.ApplyOrderBy(r => (r.Customer.FirstName ?? string.Empty) + " " + (r.Customer.LastName ?? string.Empty));
        break;
      case "customerfullnamedesc":
        spec.ApplyOrderByDescending(r => (r.Customer.FirstName ?? string.Empty) + " " + (r.Customer.LastName ?? string.Empty));
        break;
      case "startdateasc":
        spec.ApplyOrderBy(r => r.StartDate);
        break;
      case "startdatedesc":
        spec.ApplyOrderByDescending(r => r.StartDate);
        break;
      case "enddateasc":
        spec.ApplyOrderBy(r => r.EndDate);
        break;
      case "enddatedesc":
        spec.ApplyOrderByDescending(r => r.EndDate);
        break;
      case "totalpriceasc":
        spec.ApplyOrderBy(r => r.TotalPrice);
        break;
      case "totalpricedesc":
        spec.ApplyOrderByDescending(r => r.TotalPrice);
        break;
      case "createdasc":
        spec.ApplyOrderBy(r => r.CreatedAt);
        break;
      case "createddesc":
      case "latest":
        spec.ApplyOrderByDescending(r => r.CreatedAt);
        break;
      default:
        spec.ApplyOrderByDescending(r => r.CreatedAt);
        break;
    }
  }
}