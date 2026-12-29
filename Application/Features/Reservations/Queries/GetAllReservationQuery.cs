using Application.Behaviors;
using Application.Common.Models;
using Application.Features.Reservations.Dto.Responses;
using Application.Features.Reservations.Specifications;
using Application.Specifications;
using Domain.Entities.Customers;
using Domain.Entities.Vehicles;
using Domain.Repositories;
using MediatR;
using TS.Result;

namespace Application.Features.Reservations.Queries;

[Permission("Reservations.Read")]
public sealed record GetAllReservationQuery : ReservationSpecParams, IRequest<Result<PagedResponse<ReservationDto>>>;

public sealed class GetAllReservationQueryHandler(
                        IReservationRepository _reservationRepo
                    ) : IRequestHandler<GetAllReservationQuery, Result<PagedResponse<ReservationDto>>>
{
  public async Task<Result<PagedResponse<ReservationDto>>> Handle(GetAllReservationQuery _req, CancellationToken _token)
  {
    // 1. Specification oluştur (İçerisinde Include, Sorting ve Paging tanımlı)
    var spec = new GetAllReservationsSpecification(_req);

    // 2. Repository'den filtrelenmiş, sıralanmış ve sayfalanmış listeyi getir
    var reservations = await _reservationRepo.GetAsync(spec, _token);

    // 3. Toplam sayıyı al (Generic repository alt yapında Count işlemi Paging'i yok sayacak şekilde tasarlanmıştır)
    var totalCount = await _reservationRepo.CountAsync(spec, _token);

    // 4. DTO'ya güvenli bir şekilde map et
    var result = reservations.Select(r => new ReservationDto(
        Id: r.Id,
        ReservationNumber: r.ReservationNumber,
        CustomerFullName: GetCustomerFullName(r.Customer),
        VehicleInfo: GetVehicleInfo(r.Vehicle),
        PlannedStartDate: r.PlannedStartDate,
        PlannedEndDate: r.PlannedEndDate,
        PlannedDays: r.PlannedDays,
        Status: r.Status.ToString(),
        TotalPrice: r.TotalPrice,
        BillablePrice: r.BillablePrice ?? r.TotalPrice, 
        DepositAmount: r.DepositAmount,
        DepositPaid: r.DepositPaid,
        FullPaymentPaid: r.FullPaymentPaid,
        ProtectionPackageId: r.ProtectionPackageId,
        ProtectionPackageName: r.ProtectionPackage?.Name,
        ProtectionTotalPrice: r.ProtectionTotalPrice,
        HasPickupInspection: r.PickupInspection != null,
        HasReturnInspection: r.ReturnInspection != null,
        CreatedAt: r.CreatedAt
    )).ToList();

    var response = new PagedResponse<ReservationDto>(
        result,
        totalCount,
        _req.PageNumber,
        _req.PageSize
    );

    return Result<PagedResponse<ReservationDto>>.Succeed(response);
  }

  // 🚨 Null Korumalı ve Modern Switch Expression Destekli Metotlar
  private static string GetCustomerFullName(Customer? customer) =>
      customer switch
      {
        null => "Bilinmeyen Müşteri",
        { Type: CustomerType.Individual } => $"{customer.FirstName} {customer.LastName}",
        _ => customer.CompanyName ?? "Kurumsal Müşteri"
      };

  private static string GetVehicleInfo(Vehicle? vehicle) =>
      vehicle is null
          ? "Araç Bilgisi Yok"
          : $"{vehicle.Brand} {vehicle.VehicleModel?.Name ?? vehicle.Model} - {vehicle.Plate}";
}