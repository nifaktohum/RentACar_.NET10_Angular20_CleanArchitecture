// Application/Features/Inspections/Queries/GetReservationInspectionPdfQuery.cs
using Application.Common.Models;
using Application.Features.Inspections.Dto;
using Application.Services;
using Domain.Repositories;
using MediatR;
using TS.Result;

namespace Application.Features.Inspections.Queries;

public sealed record GetReservationInspectionPdfQuery(
    Guid ReservationId,
    string Mode // "pickup" | "return"
) : IRequest<Result<PdfFileResult>>;

public sealed class GetReservationInspectionPdfQueryHandler(
    IReservationRepository _reservationRepo,
    IInspectionPdfService _pdfService,
    IUserRepository _userRepo
) : IRequestHandler<GetReservationInspectionPdfQuery, Result<PdfFileResult>>
{
  public async Task<Result<PdfFileResult>> Handle(GetReservationInspectionPdfQuery _req, CancellationToken _token)
  {
    if (!string.Equals(_req.Mode, "pickup", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(_req.Mode, "return", StringComparison.OrdinalIgnoreCase))
      return Result<PdfFileResult>.Failure(400, "Geçersiz mod.");

    var reservation = await _reservationRepo.GetReservationWithDetailsAsync(_req.ReservationId, _token);
    if (reservation is null)
      return Result<PdfFileResult>.Failure(404, "Rezervasyon bulunamadı!");

    var isPickup = _req.Mode.Equals("pickup", StringComparison.OrdinalIgnoreCase);
    var inspection = isPickup ? reservation.PickupInspection : reservation.ReturnInspection;

    if (inspection is null)
      return Result<PdfFileResult>.Failure(400, isPickup ? "Teslim ekspertizi bulunamadı." : "İade ekspertizi bulunamadı.");

    // ✅ Personel ID'lerini topla
    var userIds = new List<Guid>();
    if (reservation.CreatedBy != Guid.Empty)
      userIds.Add(reservation.CreatedBy);
    if (inspection.CreatedBy != Guid.Empty && inspection.CreatedBy != reservation.CreatedBy)
      userIds.Add(inspection.CreatedBy);

    var distinctUserIds = userIds.Distinct().ToList();
    var userNames = await _userRepo.GetUserNamesByIdsAsync(distinctUserIds, _token);

    string GetUserName(Guid userId)
    {
      if (userId == Guid.Empty) return "-";
      return userNames.GetValueOrDefault(userId, "Bilinmiyor");
    }

    var model = new InspectionPdfModel
    {
      DocumentNumber = $"{reservation.ReservationNumber}-{_req.Mode.ToUpper()}",
      InspectionDate = inspection.CreatedAt,

      CustomerFullName = reservation.Customer?.FullName ?? "-",
      CustomerPhone = reservation.Customer?.PhoneNumber ?? "-",
      CustomerEmail = reservation.Customer?.Email ?? "-",

      VehicleBrand = reservation.Vehicle?.Brand ?? "-",
      VehicleModel = reservation.Vehicle?.Model ?? "-",
      VehiclePlate = reservation.Vehicle?.Plate ?? "-",

      PickupBranchName = reservation.PickupBranch?.Name ?? "-",
      ReturnBranchName = reservation.ReturnBranch?.Name,

      StaffName = GetUserName(inspection.CreatedBy),
      CreatedByName = GetUserName(reservation.CreatedBy),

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

      Extras = reservation.Extras.Select(e => new PdfExtra
      {
        Name = e.Extra?.Name ?? "-",
        Quantity = e.Quantity,
        TotalPrice = e.TotalPrice
      }).ToList(),

      PlannedStartDate = reservation.PlannedStartDate,
      PlannedEndDate = reservation.PlannedEndDate,
      ActualPickupAt = reservation.ActualPickupAt,
      ActualReturnAt = reservation.ActualReturnAt,
      CreatedAt = reservation.CreatedAt,

      // ==================== FİNANSAL ====================
      DailyPrice = reservation.DailyPrice,
      TotalDays = reservation.PlannedDays,
      TotalPrice = reservation.TotalPrice,
      DepositAmount = reservation.DepositAmount,
      RemainingAmount = reservation.RemainingAmount,
      ExtrasTotalPrice = reservation.ExtrasTotalPrice,
      ProtectionPackageName = reservation.ProtectionPackage?.Name,
      ProtectionDailyPrice = reservation.ProtectionDailyPrice ?? 0,
      ProtectionTotalPrice = reservation.ProtectionTotalPrice,
      ProtectionDeductibleAmount = reservation.ProtectionDeductibleAmount,
      BillablePrice = reservation.BillablePrice,
      IsDepositPaid = reservation.DepositPaid,
      IsFullPaid = reservation.FullPaymentPaid
    };

    var pdfBytes = isPickup
        ? _pdfService.GeneratePickupPdf(model)
        : _pdfService.GenerateReturnPdf(model);

    var fileName = (isPickup ? "Teslim_Tutanagi_" : "Iade_Tutanagi_") + reservation.ReservationNumber + ".pdf";
    return Result<PdfFileResult>.Succeed(new PdfFileResult(pdfBytes, fileName));
  }
}