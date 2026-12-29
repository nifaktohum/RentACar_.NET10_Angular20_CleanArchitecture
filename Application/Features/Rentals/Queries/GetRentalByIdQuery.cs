using Application.Behaviors;
using Application.Features.Extras.Dto;
using Application.Features.Rentals.Dto;
using Application.Features.Rentals.Specifications;
using Domain.Entities.Customers;
using Domain.Entities.Reservations.Form;
using Domain.Repositories;
using MediatR;
using TS.Result;

namespace Application.Features.Rentals.Queries;

[Permission("Rentals.Read")]
public sealed record GetRentalByIdQuery(Guid Id) : IRequest<Result<RentalDetailDto>>;

public sealed class GetRentalByIdQueryHandler(
                        IRentalRepository _rentalRepo
                    ) : IRequestHandler<GetRentalByIdQuery, Result<RentalDetailDto>>
{
  public async Task<Result<RentalDetailDto>> Handle(GetRentalByIdQuery _req, CancellationToken _token)
  {

    var rental = await _rentalRepo.GetRentalWithDetailsAsync(_req.Id, _token);
    if (rental is null)
      return Result<RentalDetailDto>.Failure("Kiralama bulunamadı!");


    var dto = new RentalDetailDto(
        Id: rental.Id,
        RentalNumber: rental.RentalNumber,
        CustomerId: rental.CustomerId,
        CustomerFullName: GetCustomerFullName(rental.Customer),
        CustomerPhone: rental.Customer?.PhoneNumber ?? "",
        CustomerEmail: rental.Customer?.Email ?? "",
        VehicleId: rental.VehicleId,
        VehicleBrand: rental.Vehicle?.Brand ?? "",
        VehicleModel: rental.Vehicle?.Model ?? "",
        VehiclePlate: rental.Vehicle?.Plate ?? "",
        PickupBranchName: rental.PickupBranch?.Name ?? "",
        ReturnBranchName: rental.ReturnBranch?.Name,
        StartDate: rental.StartDate,
        EndDate: rental.EndDate,
        TotalDays: rental.TotalDays,
        ActualPickupAt: rental.ActualPickupAt,
        ActualReturnAt: rental.ActualReturnAt,
        ReturnKilometer: rental.ReturnKilometer,
        DailyPrice: rental.DailyPrice,
        TotalPrice: rental.TotalPrice,
        BillablePrice: rental.BillablePrice,
        FullPaymentPaid: rental.FullPaymentPaid,
        FullPaymentPaidAt: rental.FullPaymentPaidAt,
        PaymentId: rental.PaymentId,
        Status: rental.Status.ToString(),
        CancellationReason: rental.CancellationReason,
        CompletedAt: rental.CompletedAt,
        CancelledAt: rental.CancelledAt,
        Extras: rental.Extras.Select(e => new RentalExtraDto(
            Id: e.Id,
            RentalId: e.RentalId,
            ExtraProductId: e.ExtraId,
            ProductName: e.Extra?.Name ?? "",
            UnitPrice: e.UnitPrice,
            Quantity: e.Quantity,
            TotalPrice: e.TotalPrice,
            PriceType: e.PriceType.ToString(),
            CreatedAt: e.CreatedAt,
            CreatedBy: e.CreatedBy
        )).ToList(),
        ProtectionPackageId: rental.ProtectionPackageId,
        ProtectionPackageName: rental.ProtectionPackage?.Name,
        ProtectionDailyPrice: rental.ProtectionDailyPrice,
        ProtectionDeductibleAmount: rental.ProtectionDeductibleAmount,
        ProtectionTotalPrice: rental.ProtectionTotalPrice,
        ExtrasTotalPrice: rental.Extras.Sum(e => e.TotalPrice),
        PickupInspection: MapInspection(rental.PickupInspection),
        ReturnInspection: MapInspection(rental.ReturnInspection),
        Notes: rental.Notes,
        AdminNotes: rental.AdminNotes,
        CreatedAt: rental.CreatedAt
    );

    return Result<RentalDetailDto>.Succeed(dto);
  }

  private static string GetCustomerFullName(Customer? customer)
  {
    if (customer == null) return "Bilinmeyen Müşteri";
    return customer.Type == CustomerType.Individual
        ? $"{customer.FirstName} {customer.LastName}"
        : customer.CompanyName ?? "Kurumsal Müşteri";
  }

  private static RentalInspectionDto? MapInspection(VehicleInspection? inspection)
  {
    if (inspection is null) return null;

    return new RentalInspectionDto(
        Id: inspection.Id,
        Type: inspection.Type.ToString(),
        Kilometer: inspection.Kilometer,
        FuelLevel: inspection.FuelLevel,
        Notes: inspection.Notes,
        CustomerSignatureBase64: inspection.CustomerSignatureBase64,
        VideoUrl: inspection.VideoUrl,
        Damages: inspection.Damages.Select(d => new RentalDamageDto(
            Location: d.Location,
            Severity: d.Severity,
            Description: d.Description,
            PhotoUrl: d.PhotoUrl,
            IsPreExisting: d.IsPreExisting,
            EstimatedCost: d.EstimatedCost
        )).ToList(),
        Photos: inspection.Photos.Select(p => new RentalPhotoDto(
            Id: p.Id,
            Category: p.Category,
            PhotoUrl: p.PhotoUrl,
            Caption: p.Caption,
            SortOrder: p.SortOrder
        )).ToList()
    );
  }
}