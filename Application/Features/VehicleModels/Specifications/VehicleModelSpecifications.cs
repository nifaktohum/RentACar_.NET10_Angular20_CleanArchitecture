using Application.Common.Extensions;
using Application.Common.Helpers.Sorting;
using Application.Specifications;
using Domain.Entities.Vehicles;
using Domain.Specifications;
using LinqKit;

namespace Application.Features.VehicleModels.Specifications;

public sealed class GetAllVehicleModelSpecifications : BaseSpecification<VehicleModel>
{
  public GetAllVehicleModelSpecifications(VehicleSpecParams? specParams)
          : base(BuildCriteria(specParams))
  {
    AddInclude(vm => vm.VehicleType);
    this.ApplyVehicleModelSorting(specParams?.Sort);
    this.ApplyPaging(specParams ?? new VehicleSpecParams());
  }

  private static System.Linq.Expressions.Expression<Func<VehicleModel, bool>> BuildCriteria(VehicleSpecParams? specParams)
  {
    var filter = PredicateBuilder.New<VehicleModel>(vm => !vm.IsDeleted);

    if (specParams == null)
      return filter;

    // IsActive filtresi
    if (specParams.IsActive.HasValue)
    {
      filter = filter.And(vm => vm.IsActive == specParams.IsActive.Value);
    }

    // Brand
    if (specParams.Brands is { Count: > 0 })
    {
      filter = filter.And(vm => specParams.Brands.Any(b => vm.Brand.ToLower().Contains(b.ToLower())));
    }

    // Model
    if (specParams.Models is { Count: > 0 })
    {
      filter = filter.And(vm => specParams.Models.Any(m => vm.Name.ToLower().Contains(m.ToLower())));
    }

    // VehicleTypeId
    if (specParams.VehicleTypeIds is { Count: > 0 })
    {
      filter = filter.And(vm => specParams.VehicleTypeIds.Contains(vm.VehicleTypeId));
    }

    // Stok filtresi
    if (specParams.IsInStock.HasValue)
    {
      if (specParams.IsInStock.Value)
        filter = filter.And(vm => vm.Vehicles.Any(v =>
            v.Status == VehicleStatus.Available && v.IsActive && !v.IsDeleted));
      else
        filter = filter.And(vm => !vm.Vehicles.Any(v =>
            v.Status == VehicleStatus.Available && v.IsActive && !v.IsDeleted));
    }

    // MinStock
    if (specParams.MinStock.HasValue)
    {
      var min = specParams.MinStock.Value;
      filter = filter.And(vm => vm.Vehicles.Count(v => v.IsActive && !v.IsDeleted) >= min);
    }

    // MaxStock
    if (specParams.MaxStock.HasValue)
    {
      var max = specParams.MaxStock.Value;
      filter = filter.And(vm => vm.Vehicles.Count(v => v.IsActive && !v.IsDeleted) <= max);
    }

    // SearchTerm
    if (!string.IsNullOrWhiteSpace(specParams.SearchTerm))
    {
      var term = specParams.SearchTerm.ToLower();
      filter = filter.And(vm => vm.Brand.ToLower().Contains(term) || vm.Name.ToLower().Contains(term));
    }

    return filter;
  }
}

public sealed class GetVehicleModelByIdSpecification : BaseSpecification<VehicleModel>
{
  public GetVehicleModelByIdSpecification(Guid id)
      : base(vm => vm.Id == id && !vm.IsDeleted && vm.IsActive)
  {
    AddInclude(vm => vm.VehicleType);
  }
}

public sealed class GetVehicleModelWithVehiclesSpecification : BaseSpecification<VehicleModel>
{
  public GetVehicleModelWithVehiclesSpecification(Guid id)
      : base(vm => vm.Id == id && !vm.IsDeleted)
  {
    AddInclude(vm => vm.Vehicles);
  }
}