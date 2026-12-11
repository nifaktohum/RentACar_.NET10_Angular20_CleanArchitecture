using Application.Features.Dashboard.Dto;
using Application.Features.Dashboard.Specifications;
using Application.Specifications;
using Domain.Entities.Customers;
using Domain.Repositories;
using MediatR;
using TS.Result;

namespace Application.Features.Dashboard.Queries;

public sealed record GetRecentReservationsQuery(DashboardSpecParams SpecParams) : IRequest<Result<List<RecentReservationDto>>>;

public sealed class GetRecentReservationsQueryHandler(
                              IReservationRepository _reservationRepo
                    ) : IRequestHandler<GetRecentReservationsQuery, Result<List<RecentReservationDto>>>
{
  public async Task<Result<List<RecentReservationDto>>> Handle(GetRecentReservationsQuery _req, CancellationToken _token)
  {
    // Varsayılan değerler
    var baseParams = _req.SpecParams ?? new DashboardSpecParams();
    var recentCount = baseParams.RecentCount ?? 5;

    var specParams = baseParams with
    {
      RecentCount = recentCount,
      PageNumber = 1,
      PageSize = recentCount
    };

    var spec = new RecentReservationsSpecification(specParams);
    var recentReservations = await _reservationRepo.GetAsync(spec, _token);

    var result = recentReservations
            .Select(r => new RecentReservationDto
            {
              Id = r.Id,
              ReservationNumber = r.ReservationNumber,
              CustomerName = r.Customer is null
                  ? "-"
                  : r.Customer.Type == CustomerType.Individual
                      ? $"{r.Customer.FirstName} {r.Customer.LastName}".Trim()
                      : r.Customer.CompanyName ?? "-",
              CustomerType = r.Customer?.Type.ToString() ?? string.Empty,
              VehiclePlate = r.Vehicle?.Plate ?? "-",
              VehicleBrandModel = r.Vehicle is null
                  ? "-"
                  : $"{r.Vehicle.Brand} {r.Vehicle.Model}".Trim(),
              PlannedStartDate = r.PlannedStartDate,
              PlannedEndDate = r.PlannedEndDate,
              TotalPrice = r.TotalPrice,
              Status = r.Status.ToString(),
              CreatedAt = r.CreatedAt
            })
            .ToList();

    return Result<List<RecentReservationDto>>.Succeed(result);
  }
}