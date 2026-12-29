using Application.Features.Reservations.Dto.Responses;
using Domain.Entities.Reservations.Enum;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TS.Result;

namespace Application.Features.Reservations.Queries;

public sealed record GetReservationStatsQuery : IRequest<Result<ReservationStatsDto>>;

public sealed class GetReservationStatsQueryHandler(
    IReservationRepository _reservationRepo
) : IRequestHandler<GetReservationStatsQuery, Result<ReservationStatsDto>>
{
  public async Task<Result<ReservationStatsDto>> Handle(
      GetReservationStatsQuery _req,
      CancellationToken _token)
  {
    try
    {
      // 1. Tüm statülerin sayısı
      var statusCounts = await _reservationRepo
          .GetAll()
          .Where(r => !r.IsDeleted)
          .GroupBy(r => r.Status)
          .Select(g => new { Status = g.Key, Count = g.Count() })
          .ToListAsync(_token);

      // Confirmed olanları pickup durumuna göre böl
      var confirmedGroups = await _reservationRepo
          .GetAll()
          .Where(r => !r.IsDeleted && r.Status == ReservationStatus.Confirmed)
          .Select(r => new
          {
            HasPickup = r.Inspections.Any(i => i.Type == InspectionType.Pickup),
            r.FullPaymentPaid,
            r.DepositPaid
          })
          .ToListAsync(_token);

      int pickupConfirmedCount = confirmedGroups.Count(x => x.HasPickup);            // pickup yapılmış → aslında "Kirada"

      int fullPaidCount = confirmedGroups.Count(x => !x.HasPickup && x.FullPaymentPaid);
      int depositOnlyCount = confirmedGroups.Count(x => !x.HasPickup && x.DepositPaid && !x.FullPaymentPaid);
      int confirmedNoPaymentCount = confirmedGroups.Count(x => !x.HasPickup && !x.DepositPaid);
      var counts = statusCounts.ToDictionary(x => x.Status, x => x.Count);

      int GetCount(ReservationStatus status) => counts.GetValueOrDefault(status, 0);

      var total = statusCounts.Sum(x => x.Count);

      var result = new ReservationStatsDto(
          TotalCount: total,
          PendingPaymentCount: GetCount(ReservationStatus.PendingPayment),
          ConfirmedCount: GetCount(ReservationStatus.Confirmed) - pickupConfirmedCount,
          DepositOnlyCount: depositOnlyCount,
          FullPaidCount: fullPaidCount,
          ActiveCount: GetCount(ReservationStatus.Active) + pickupConfirmedCount,
          CompletedCount: GetCount(ReservationStatus.Completed),
          ExpiredCount: GetCount(ReservationStatus.Expired),
          NoShowCount: GetCount(ReservationStatus.NoShow),
          CancelledCount: GetCount(ReservationStatus.Cancelled)
      );

      return Result<ReservationStatsDto>.Succeed(result);
    }
    catch (Exception _ex)
    {
      return Result<ReservationStatsDto>.Failure(
          500,
          $"İstatistikler alınırken hata oluştu: {_ex.Message}");
    }
  }
}