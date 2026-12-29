using Application.Behaviors;
using Application.Common.Extensions;
using Application.Common.Models;
using Application.Features.VehicleModels.Dto;
using Application.Specifications;
using Domain.Entities.Vehicles;
using Domain.Repositories.Vehicles;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TS.Result;
using Application.Features.VehicleModels.Specifications;

namespace Application.Features.VehicleModels.Queries;

[Permission("VehicleModels.Read")]
public sealed record GetAllVehicleModelsQuery : VehicleSpecParams, IRequest<Result<PagedResponse<VehicleModelListDto>>>;

public sealed class GetAllVehicleModelsQueryHandler(
    IVehicleModelRepository _vehicleModelRepo
) : IRequestHandler<GetAllVehicleModelsQuery, Result<PagedResponse<VehicleModelListDto>>>
{
  public async Task<Result<PagedResponse<VehicleModelListDto>>> Handle(GetAllVehicleModelsQuery _req, CancellationToken _token)
  {
    // 1. Specification oluştur
    var spec = new GetAllVehicleModelSpecifications(_req);

    // 2. Query oluştur
    var query = spec.Criteria != null
        ? _vehicleModelRepo.Where(spec.Criteria)
        : _vehicleModelRepo.GetAll();


    // Toplam sayı
    var totalCount = await query.CountAsync(_token);

    // 4. Sıralama (Extension metot)
    query = query.ApplyOrdering(spec);

    // 5. Sayfalama
    if (spec.IsPagingEnabled)
    {
      query = query.Skip(spec.Skip).Take(spec.Take);
    }

    // 6. Verileri çek ve DTO'ya Map et (Projection kullanarak Stock hatasını çözüyoruz)
    var items = await query.Select(x => new VehicleModelListDto(
        x.Id,
        x.Brand,
        x.Name,
        x.Description,
        x.Vehicles.Count(v => v.IsActive && !v.IsDeleted),
        x.Vehicles.Count(v =>
            v.Status == VehicleStatus.Available && v.IsActive && !v.IsDeleted),
        x.Vehicles.Any(v =>
            v.Status == VehicleStatus.Available && v.IsActive && !v.IsDeleted),
        x.IsActive,
        x.VehicleTypeId,
        x.VehicleType != null ? x.VehicleType.Name : "Belirtilmemiş",
        x.CreatedAt
    )).ToListAsync(_token);

    // 7. PagedResponse oluştur
    var response = new PagedResponse<VehicleModelListDto>(
        items,
        totalCount,
        _req.PageNumber,
        _req.PageSize
    );

    return Result<PagedResponse<VehicleModelListDto>>.Succeed(response);
  }
}