using Application.Features.Dashboard.Dto;
using Application.Features.Dashboard.Specifications;
using Application.Specifications;
using Domain.Entities.Customers;
using Domain.Repositories;
using MediatR;
using TS.Result;

namespace Application.Features.Dashboard.Queries;

public sealed record GetUpcomingReturnsQuery(DashboardSpecParams SpecParams) : IRequest<Result<List<UpcomingReturnDto>>>;

public sealed class GetUpcomingReturnsQueryHandler(
                          IReservationRepository _reservationRepo
                    ) : IRequestHandler<GetUpcomingReturnsQuery, Result<List<UpcomingReturnDto>>>
{
  public async Task<Result<List<UpcomingReturnDto>>> Handle(GetUpcomingReturnsQuery _req, CancellationToken _token)
  {
    var specParams = _req.SpecParams ?? new DashboardSpecParams();
    var now = DateTimeOffset.UtcNow;
    var days = specParams.UpcomingDays ?? 3;
    var threshold = now.AddDays(days);

    var spec = new UpcomingReturnsSpecification(now, threshold, specParams);
    var upcomingReservations = await _reservationRepo.GetAsync(spec, _token);


    var result = upcomingReservations
            .Select(r => new UpcomingReturnDto
            {
              ReservationId = r.Id,
              ReservationNumber = r.ReservationNumber,
              CustomerName = r.Customer is null
                  ? "-"
                  : r.Customer.Type == CustomerType.Individual
                      ? $"{r.Customer.FirstName} {r.Customer.LastName}".Trim()
                      : r.Customer.CompanyName ?? "-",
              VehiclePlate = r.Vehicle?.Plate ?? "-",
              PlannedEndDate = r.PlannedEndDate,
              DaysRemaining = (int)Math.Ceiling((r.PlannedEndDate - now).TotalDays)
            })
            .ToList();

    return Result<List<UpcomingReturnDto>>.Succeed(result);
  }
}