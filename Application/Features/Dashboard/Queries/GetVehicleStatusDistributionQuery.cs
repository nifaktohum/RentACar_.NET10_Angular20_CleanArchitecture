using Application.Features.Dashboard.Dto;
using Application.Features.Dashboard.Specifications;
using Application.Specifications;
using Domain.Entities.Vehicles;
using Domain.Repositories.Vehicles;
using MediatR;
using TS.Result;

namespace Application.Features.Dashboard.Queries;

public sealed record GetVehicleStatusDistributionQuery(DashboardSpecParams SpecParams) : IRequest<Result<List<VehicleStatusDistributionDto>>>;

public sealed class GetVehicleStatusDistributionQueryHandler(
                          IVehicleRepository _vehicleRepo
                    ) : IRequestHandler<GetVehicleStatusDistributionQuery, Result<List<VehicleStatusDistributionDto>>>
{
  public async Task<Result<List<VehicleStatusDistributionDto>>> Handle(GetVehicleStatusDistributionQuery _req, CancellationToken _token)
  {

    var spec = new VehicleStatusDistributionSpecification(_req.SpecParams);
    var vehicles = await _vehicleRepo.GetListWithSpecAsync(spec, _token);

    var total = vehicles.Count;
    if (total == 0) return Result<List<VehicleStatusDistributionDto>>.Succeed(new List<VehicleStatusDistributionDto>());

    var distribution = Enum.GetValues<VehicleStatus>()
        .Select(status =>
        {
          var count = vehicles.Count(v => v.Status == status);
          return new VehicleStatusDistributionDto
          {
            Status = status.ToString(),
            Count = count,
            Percentage = Math.Round((decimal)count / total * 100, 2)
          };
        })
        .Where(x => x.Count > 0)
        .ToList();

    return Result<List<VehicleStatusDistributionDto>>.Succeed(distribution);
  }
}