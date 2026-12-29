using Application.Behaviors;
using Application.Common.Models;
using Application.Features.Rentals.Dto;
using Application.Features.Rentals.Specifications;
using Application.Specifications;
using Domain.Entities.Customers;
using Domain.Repositories;
using MediatR;
using TS.Result;

namespace Application.Features.Rentals.Queries;

[Permission("Rentals.Read")]
public sealed record GetAllRentalQuery : RentalSpecParams, IRequest<Result<PagedResponse<RentalListDto>>>;

public sealed class GetAllRentalQueryHandler(
                        IRentalRepository _rentalRepo
                    ) : IRequestHandler<GetAllRentalQuery, Result<PagedResponse<RentalListDto>>>
{
  public async Task<Result<PagedResponse<RentalListDto>>> Handle(GetAllRentalQuery _req, CancellationToken _token)
  {
    // 1. Specification oluştur
    var spec = new GetAllRentalsSpecification(_req);

    // 2. Repository'den listeyi getir
    var rentals = await _rentalRepo.GetAsync(spec, _token);

    // 3. Toplam sayıyı al
    var totalCount = await _rentalRepo.CountAsync(spec, _token);

    // 4. DTO'ya map et
    var result = rentals.Select(r => new RentalListDto(
        Id: r.Id,
        RentalNumber: r.RentalNumber,
        CustomerFullName: GetCustomerFullName(r.Customer),
        VehicleInfo: GetVehicleInfo(r.Vehicle),
        StartDate: r.StartDate,
        EndDate: r.EndDate,
        TotalDays: r.TotalDays,
        Status: r.Status.ToString(),
        TotalPrice: r.TotalPrice,
        BillablePrice: r.BillablePrice ?? r.TotalPrice, // ✅ eklendi
        FullPaymentPaid: r.FullPaymentPaid,
        ProtectionPackageId: r.ProtectionPackageId,
        ProtectionPackageName: r.ProtectionPackage?.Name,
        ProtectionTotalPrice: r.ProtectionTotalPrice,
        HasPickupInspection: r.PickupInspection != null,
        HasReturnInspection: r.ReturnInspection != null,
        CreatedAt: r.CreatedAt
    )).ToList();

    var response = new PagedResponse<RentalListDto>(result, totalCount, _req.PageNumber, _req.PageSize);

    return Result<PagedResponse<RentalListDto>>.Succeed(response);
  }

  private static string GetCustomerFullName(Customer? customer) =>
    customer switch
    {
      null => "Bilinmeyen Müşteri",
      { Type: CustomerType.Individual } => $"{customer.FirstName} {customer.LastName}",
      _ => customer.CompanyName ?? "Kurumsal Müşteri"
    };

  private static string GetVehicleInfo(Domain.Entities.Vehicles.Vehicle? vehicle) =>
      vehicle is null
          ? "Araç Bilgisi Yok"
          : $"{vehicle.Brand} {vehicle.Model} - {vehicle.Plate}";
}
