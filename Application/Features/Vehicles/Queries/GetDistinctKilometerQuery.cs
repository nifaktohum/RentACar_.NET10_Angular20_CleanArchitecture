using Domain.Repositories.Vehicles;
using MediatR;
using TS.Result;

namespace Application.Features.Vehicles.Queries;

public sealed record GetDistinctKilometerQuery(Guid VehicleId) : IRequest<Result<int>>;

public sealed class GetVehicleCurrentKilometerQueryHandler(
    IVehicleRepository _vehicleRepo
) : IRequestHandler<GetDistinctKilometerQuery, Result<int>>
{
  public async Task<Result<int>> Handle(GetDistinctKilometerQuery _req, CancellationToken _token)
  {
    var vehicle = await _vehicleRepo.GetByIdAsync(_req.VehicleId, _token);
    if (vehicle == null) return Result<int>.Failure(404, "Araç bulunamadı!");

    return Result<int>.Succeed(vehicle.CurrentKilometer);
  }
}