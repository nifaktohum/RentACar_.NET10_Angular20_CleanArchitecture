using Application.Common.Extensions;
using Application.Common.Helpers.Filters;
using Application.Common.Helpers.Sorting;
using Application.Specifications;
using Domain.Entities.Rentals;
using Domain.Specifications;

namespace Application.Features.Rentals.Specifications;

public sealed class RentalByIdSpecification : BaseSpecification<Rental>
{
  public RentalByIdSpecification(Guid id)
      : base(r => r.Id == id && !r.IsDeleted)
  {
  }
}

public sealed class RentalByIdWithDetailsSpecification : BaseSpecification<Rental>
{
  public RentalByIdWithDetailsSpecification(Guid id)
      : base(r => r.Id == id && !r.IsDeleted)
  {
    AddInclude(r => r.Customer);
    AddInclude(r => r.Vehicle);
    AddInclude(r => r.PickupBranch);
    AddInclude(r => r.ReturnBranch!);
    AddInclude(r => r.ProtectionPackage!);
    AddInclude("Extras.Extra");

    // ✅ EKSPERTİZ EKLEMELERİ
    AddInclude(r => r.Inspections);
    AddInclude("Inspections.Damages");
    AddInclude("Inspections.Photos");
  }
}

public sealed class GetAllRentalsSpecification : BaseSpecification<Rental>
{
  public GetAllRentalsSpecification(RentalSpecParams? specParams, bool includeAll = false)
      : base(RentalFilterExtensions.BuildFilter(specParams, includeAll))
  {
    AddInclude(r => r.Customer);
    AddInclude(r => r.Vehicle);
    AddInclude(r => r.PickupBranch);
    AddInclude(r => r.ProtectionPackage!);

    // ✅ EKSPERTİZ EKLEMELERİ (Liste için gerekliyse)
    AddInclude(r => r.Inspections);
    AddInclude("Inspections.Damages");
    AddInclude("Inspections.Photos");

    this.ApplyRentalSorting(specParams?.Sort);
    this.ApplyPaging(specParams ?? new RentalSpecParams());
  }
}
