using Application.Features.Dashboard.Dto;
using Domain.Entities.Reservations.Enum;
using Domain.Entities.Vehicles;
using Domain.Repositories;
using Domain.Repositories.Vehicles;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TS.Result;

namespace Application.Features.Dashboard.Queries;

public sealed record GetDashboardStatsQuery : IRequest<Result<DashboardStatsDto>>;

public sealed class GetDashboardStatsQueryHandler(
                          IVehicleRepository _vehicleRepo,
                          ICustomerRepository _customerRepo,
                          IReservationRepository _reservationRepo
                    ) : IRequestHandler<GetDashboardStatsQuery, Result<DashboardStatsDto>>
{
  public async Task<Result<DashboardStatsDto>> Handle(GetDashboardStatsQuery _req, CancellationToken _token)
  {
    // ============ ARAÇ İSTATİSTİKLERİ (Veritabanında count) ============
    var totalVehicles = await _vehicleRepo.CountAsync(_token);

    var availableVehicles = await _vehicleRepo.CountAsync(v => v.Status == VehicleStatus.Available && v.IsActive && !v.IsDeleted, _token);

    var rentedVehicles = await _vehicleRepo.CountAsync(v => v.Status == VehicleStatus.Rented && v.IsActive && !v.IsDeleted, _token);

    var maintenanceVehicles = await _vehicleRepo.CountAsync(v => v.Status == VehicleStatus.Maintenance && v.IsActive && !v.IsDeleted, _token);

    var outOfServiceVehicles = await _vehicleRepo.CountAsync(v => v.Status == VehicleStatus.OutOfService && v.IsActive && !v.IsDeleted, _token);

    // ============ MÜŞTERİ İSTATİSTİKLERİ ============
    var totalCustomers = await _customerRepo.CountAsync(_token);

    // ============ REZERVASYON İSTATİSTİKLERİ (Veritabanında count) ============
    var activeReservations = await _reservationRepo.CountAsync(
        r => r.Status == ReservationStatus.Active && !r.IsDeleted, _token);

    var pendingReservations = await _reservationRepo.CountAsync(r => (r.Status == ReservationStatus.PendingPayment 
                                                                        || (r.Status == ReservationStatus.Confirmed && !r.FullPaymentPaid))
                                                                        && !r.IsDeleted, _token);

    // ============ GELİR HESABI (Veritabanında Sum) ============
    var today = DateTimeOffset.UtcNow.Date;
    var todayRevenue = await _reservationRepo.GetAll()
                                              .Where(r => r.CreatedAt.Date == today && r.Status == ReservationStatus.Completed && !r.IsDeleted)
                                              .SumAsync(r => r.BillablePrice ?? r.TotalPrice, _token);

    var totalRevenue = await _reservationRepo.GetAll()
                                              .Where(r => r.Status == ReservationStatus.Completed && !r.IsDeleted)
                                              .SumAsync(r => r.BillablePrice ?? r.TotalPrice, _token);

    var pendingRevenue = await _reservationRepo.GetAll()
                                              .Where(r => r.Status == ReservationStatus.Confirmed && !r.FullPaymentPaid && !r.IsDeleted)
                                              .SumAsync(r => r.RemainingAmount, _token);

    var dto = new DashboardStatsDto
    {
      TotalVehicles = totalVehicles,
      TotalCustomers = totalCustomers,
      ActiveReservations = activeReservations,
      PendingReservations = pendingReservations,
      TodayRevenue = todayRevenue,
      TotalRevenue = totalRevenue,
      PendingRevenue = pendingRevenue,
      AvailableVehicles = availableVehicles,
      RentedVehicles = rentedVehicles,
      MaintenanceVehicles = maintenanceVehicles,
      OutOfServiceVehicles = outOfServiceVehicles
    };

    return Result<DashboardStatsDto>.Succeed(dto);
  }
}