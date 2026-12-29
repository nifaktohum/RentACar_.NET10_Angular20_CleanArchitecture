// Application/Features/Inspections/Queries/GetRentalInspectionPdfQuery.cs
using Application.Common.Models;
using Application.Features.Inspections.Dto;
using Application.Services;
using Domain.Entities.Rentals;
using Domain.Repositories;
using MediatR;
using TS.Result;

namespace Application.Features.Inspections.Queries;

public sealed record GetRentalInspectionPdfQuery(
    Guid RentalId,
    string Mode // "pickup" | "return"
) : IRequest<Result<PdfFileResult>>;

public sealed class GetRentalInspectionPdfQueryHandler(
    IRentalRepository _rentalRepo,
    IInspectionPdfService _pdfService,
    IUserRepository _userRepo
) : IRequestHandler<GetRentalInspectionPdfQuery, Result<PdfFileResult>>
{
  public async Task<Result<PdfFileResult>> Handle(GetRentalInspectionPdfQuery _req, CancellationToken _token)
  {
    if (!string.Equals(_req.Mode, "pickup", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(_req.Mode, "return", StringComparison.OrdinalIgnoreCase))
      return Result<PdfFileResult>.Failure(400, "Geçersiz mod. 'pickup' veya 'return' olmalı.");

    var rental = await _rentalRepo.GetRentalWithDetailsAsync(_req.RentalId, _token);
    if (rental is null) return Result<PdfFileResult>.Failure(404, "Kiralama bulunamadı!");

    var isPickup = _req.Mode.Equals("pickup", StringComparison.OrdinalIgnoreCase);
    var inspection = isPickup ? rental.PickupInspection : rental.ReturnInspection;

    if (inspection is null)
      return Result<PdfFileResult>.Failure(400, isPickup ? "Teslim ekspertizi bulunamadı." : "İade ekspertizi bulunamadı.");

    // ✅ Personel ID'lerini topla
    var userIds = new List<Guid>();
    if (rental.CreatedBy != Guid.Empty) userIds.Add(rental.CreatedBy);
    if (inspection.CreatedBy != Guid.Empty && inspection.CreatedBy != rental.CreatedBy)
      userIds.Add(inspection.CreatedBy);

    var distinctUserIds = userIds.Distinct().ToList();
    var userNames = await _userRepo.GetUserNamesByIdsAsync(distinctUserIds, _token);

    string GetUserName(Guid userId)
    {
      if (userId == Guid.Empty) return "-";
      return userNames.GetValueOrDefault(userId, "Bilinmiyor");
    }

    // ✅ Gecikme gün hesabı
    var overdueDays = 0;
    if (rental.ActualReturnAt.HasValue && rental.ActualReturnAt.Value > rental.EndDate)
      overdueDays = (int)Math.Ceiling((rental.ActualReturnAt.Value - rental.EndDate).TotalDays);

    var model = new InspectionPdfModel
    {
      DocumentNumber = $"{rental.RentalNumber}-{_req.Mode.ToUpper()}",
      InspectionDate = inspection.CreatedAt,

      CustomerFullName = rental.Customer?.FullName ?? "-",
      CustomerPhone = rental.Customer?.PhoneNumber ?? "-",
      CustomerEmail = rental.Customer?.Email ?? "-",

      VehicleBrand = rental.Vehicle?.Brand ?? "-",
      VehicleModel = rental.Vehicle?.Model ?? "-",
      VehiclePlate = rental.Vehicle?.Plate ?? "-",

      PickupBranchName = rental.PickupBranch?.Name ?? "-",
      ReturnBranchName = rental.ReturnBranch?.Name,

      StaffName = GetUserName(inspection.CreatedBy),
      CreatedByName = GetUserName(rental.CreatedBy),

      Kilometer = inspection.Kilometer,
      FuelLevel = inspection.FuelLevel,
      Notes = inspection.Notes,
      CustomerSignatureBase64 = inspection.CustomerSignatureBase64,

      Damages = inspection.Damages.Select(d => new PdfDamage
      {
        Location = d.Location,
        Severity = d.Severity,
        Description = d.Description,
        IsPreExisting = d.IsPreExisting,
        EstimatedCost = d.EstimatedCost
      }).ToList(),

      Photos = inspection.Photos.Select(p => new PdfPhoto
      {
        Category = p.Category,
        PhotoUrl = p.PhotoUrl,
        Caption = p.Caption
      }).ToList(),

      Extras = rental.Extras.Select(e => new PdfExtra
      {
        Name = e.Extra?.Name ?? "-",
        Quantity = e.Quantity,
        TotalPrice = e.TotalPrice
      }).ToList(),

      PlannedStartDate = rental.StartDate,
      PlannedEndDate = rental.EndDate,
      ActualPickupAt = rental.ActualPickupAt,
      ActualReturnAt = rental.ActualReturnAt,
      CreatedAt = rental.CreatedAt,

      // ==================== FİNANSAL ====================
      DailyPrice = rental.DailyPrice,
      TotalDays = rental.TotalDays,
      TotalPrice = rental.TotalPrice,
      ExtrasTotalPrice = rental.Extras.Sum(e => e.TotalPrice),
      ProtectionPackageName = rental.ProtectionPackage?.Name,
      ProtectionDailyPrice = rental.ProtectionDailyPrice ?? 0,
      ProtectionTotalPrice = rental.ProtectionTotalPrice,
      ProtectionDeductibleAmount = rental.ProtectionDeductibleAmount,
      BillablePrice = rental.BillablePrice,

      // ==================== İADE DURUMU ====================
      IsOverdue = rental.Status == RentalStatus.Overdue,
      OverdueDays = overdueDays
    };

    var pdfBytes = isPickup
        ? _pdfService.GeneratePickupPdf(model)
        : _pdfService.GenerateReturnPdf(model);

    var fileName = (isPickup ? "Teslim_Tutanagi_" : "Iade_Tutanagi_") + rental.RentalNumber + ".pdf";
    return Result<PdfFileResult>.Succeed(new PdfFileResult(pdfBytes, fileName));
  }
}