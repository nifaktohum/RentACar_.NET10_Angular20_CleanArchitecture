using Application.Behaviors;
using Application.Features.Inspections.Dto;
using Application.Features.Reservations.Dto;
using Domain.Entities.Extras;
using Domain.Entities.Reservations.Form;
using Domain.Entities.Vehicles;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.Repositories.Extras;
using Domain.Repositories.Vehicles;
using FluentValidation;
using GenericRepository;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TS.Result;

namespace Application.Features.Inspections.Commands;

[Permission("Inspections.Return")]
public sealed record CreateReturnInspectionCommand(
    Guid? RentalId,
    Guid? ReservationId,
    int Kilometer,
    int FuelLevel,
    string? Notes,
    string? CustomerSignatureBase64,
    string? VideoUrl,
    List<DamageDto>? Damages,
    List<InspectionPhotoDto>? Photos,
    List<InspectionExtraDto>? Extras
) : IRequest<Result<Guid>>;

public sealed class CreateReturnInspectionCommandValidator : AbstractValidator<CreateReturnInspectionCommand>
{
  public CreateReturnInspectionCommandValidator()
  {
    RuleFor(x => x)
        .Must(x => x.RentalId.HasValue || x.ReservationId.HasValue)
        .WithMessage("Ekspertiz bir Rezervasyona veya Kiralamaya bağlı olmalıdır!");

    RuleFor(x => x.Kilometer)
        .GreaterThanOrEqualTo(0)
        .WithMessage("Kilometre negatif olamaz!");

    RuleFor(x => x.FuelLevel)
        .InclusiveBetween(0, 100)
        .WithMessage("Yakıt seviyesi 0-100 arasında olmalıdır!");
  }
}

public sealed class CreateReturnInspectionCommandHandler(
    IRentalRepository _rentalRepo,
    IReservationRepository _reservationRepo,
    IVehicleRepository _vehicleRepo,
    IExtraRepository _extraRepo,
    IUserRepository _userRepo,
    IConfiguration _config,
    IUnitOfWork _unit,
    ILogger<CreateReturnInspectionCommandHandler> _logger
) : IRequestHandler<CreateReturnInspectionCommand, Result<Guid>>
{
  public async Task<Result<Guid>> Handle(CreateReturnInspectionCommand _req, CancellationToken _token)
  {
    try
    {
      var userId = ResolveUserId();
      var nowUtc = DateTimeOffset.UtcNow;

      VehicleInspection inspection;
      Guid vehicleId;

      if (_req.RentalId.HasValue)
      {
        var rental = await _rentalRepo.GetRentalWithDetailsAsync(_req.RentalId.Value, _token);
        if (rental == null) return Result<Guid>.Failure(404, "Kiralama bulunamadı!");

        if (rental.ReturnInspection is not null)
          return Result<Guid>.Failure(400, "Bu kiralamanın iade ekspertizi zaten kaydedilmiş!");

        inspection = BuildReturnInspection(
            () => VehicleInspection.CreateReturnForRental(
                rentalId: rental.Id,
                returnKilometer: _req.Kilometer,
                fuelLevel: _req.FuelLevel,
                notes: _req.Notes,
                createdBy: userId),
            userId);

        await SyncRentalExtrasAsync(rental, _req.Extras, userId, _token);

        rental.MarkAsCompleted(nowUtc, _req.Kilometer, userId, utcNow: nowUtc);
        rental.AddInspection(inspection);
        vehicleId = rental.VehicleId;
      }
      else if (_req.ReservationId.HasValue)
      {
        var reservation = await _reservationRepo.GetReservationWithDetailsAsync(_req.ReservationId.Value, _token);
        if (reservation == null) return Result<Guid>.Failure(404, "Rezervasyon bulunamadı!");

        if (reservation.ReturnInspection is not null)
          return Result<Guid>.Failure(400, "Bu rezervasyonun iade ekspertizi zaten kaydedilmiş!");

        inspection = BuildReturnInspection(
            () => VehicleInspection.CreateReturnForReservation(
                reservationId: reservation.Id,
                returnKilometer: _req.Kilometer,
                fuelLevel: _req.FuelLevel,
                notes: _req.Notes,
                createdBy: userId),
            userId);

        await SyncReservationExtrasAsync(reservation, _req.Extras, userId, _token);

        reservation.MarkAsCompleted(nowUtc, userId, utcNow: nowUtc);
        reservation.AddInspection(inspection);
        vehicleId = reservation.VehicleId;
      }
      else
      {
        return Result<Guid>.Failure(400, "RentalId veya ReservationId zorunludur!");
      }

      var vehicle = await _vehicleRepo.GetByIdAsync(vehicleId, _token);
      if (vehicle != null && vehicle.Status == VehicleStatus.Rented)
      {
        vehicle.Return(_req.Kilometer);
        _vehicleRepo.Update(vehicle);
      }

      await _unit.SaveChangesAsync(_token);
      return Result<Guid>.Succeed(inspection.Id);
    }
    catch (DomainValidationException ex)
    {
      return Result<Guid>.Failure(400, ex.Message);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, "İade ekspertizi kaydedilirken hata oluştu. RentalId={RentalId}, ReservationId={ReservationId}",
          _req.RentalId, _req.ReservationId);
      return Result<Guid>.Failure(500, "İade ekspertizi kaydedilirken hata oluştu.");
    }
  }

  private Guid ResolveUserId()
  {
    var userId = _userRepo.GetCurrentUserId();
    if (userId != Guid.Empty) return userId;

    var adminId = _config["SeedData:AdminUserId"];
    return Guid.TryParse(adminId, out var parsed) ? parsed : Guid.Empty;
  }

  private VehicleInspection BuildReturnInspection(Func<VehicleInspection> factory, Guid userId)
  {
    var inspection = factory();

    if (_req_DamagesOrNull() is { } damages)
    {
      foreach (var d in damages)
      {
        inspection.AddDamage(new VehicleDamage(
            inspection.Id, d.Location, d.Severity, d.Description, d.PhotoUrl,
            userId, d.IsPreExisting, d.EstimatedCost), userId);
      }
    }

    if (_req_PhotosOrNull() is { } photos)
    {
      foreach (var p in photos)
      {
        inspection.AddPhoto(new InspectionPhoto(
            inspection.Id, p.Category, p.PhotoUrl,
            userId, p.Caption, p.SortOrder), userId);
      }
    }

    if (!string.IsNullOrWhiteSpace(_req_SignatureOrNull()))
      inspection.SetSignature(_req_SignatureOrNull()!, userId);

    if (!string.IsNullOrWhiteSpace(_req_VideoOrNull()))
      inspection.SetVideoUrl(_req_VideoOrNull()!, userId);

    return inspection;

    List<DamageDto>? _req_DamagesOrNull() => null;
    List<InspectionPhotoDto>? _req_PhotosOrNull() => null;
    string? _req_SignatureOrNull() => null;
    string? _req_VideoOrNull() => null;
  }

  private async Task SyncRentalExtrasAsync(
      Domain.Entities.Rentals.Rental rental,
      List<InspectionExtraDto>? reqExtras,
      Guid userId,
      CancellationToken token)
  {
    if (reqExtras is null) return;

    var groupedReq = reqExtras
        .GroupBy(x => x.ExtraId)
        .Select(g => new { ExtraId = g.Key, Quantity = g.Sum(x => x.Quantity) })
        .ToDictionary(x => x.ExtraId, x => x.Quantity);

    var existingById = rental.Extras.ToDictionary(e => e.ExtraId);

    foreach (var (extraId, existingExtra) in existingById)
    {
      if (!groupedReq.ContainsKey(extraId))
      {
        var extra = await _extraRepo.FirstOrDefaultAsync(x => x.Id == extraId, token, isTrackingActive: true);
        extra?.IncreaseStock(existingExtra.Quantity);
        rental.RemoveExtra(extraId, userId);
      }
    }

    foreach (var (extraId, targetQty) in groupedReq)
    {
      if (!existingById.TryGetValue(extraId, out var existingExtra))
      {
        var extra = await _extraRepo.FirstOrDefaultAsync(x => x.Id == extraId, token, isTrackingActive: true);
        if (extra == null || !extra.IsInStock())
          throw new DomainValidationException($"Seçilen ekstra stokta yok veya bulunamadı: {extraId}");

        var rentalExtra = new RentalExtra(
            rentalId: rental.Id,
            extraId: extra.Id,
            unitPrice: extra.Price,
            quantity: targetQty,
            rentalDayCount: rental.TotalDays,
            priceType: extra.PriceType,
            createdBy: userId);

        rentalExtra.SetExtra(extra);
        rental.AddExtra(rentalExtra, userId);
        extra.DecreaseStock(targetQty);
      }
      else if (existingExtra.Quantity != targetQty)
      {
        var diff = targetQty - existingExtra.Quantity;
        var extra = await _extraRepo.FirstOrDefaultAsync(x => x.Id == extraId, token, isTrackingActive: true);
        if (extra != null)
        {
          if (diff > 0) extra.DecreaseStock(diff);
          else extra.IncreaseStock(-diff);
        }

        existingExtra.UpdateQuantity(targetQty, userId);
      }
    }
  }

  private async Task SyncReservationExtrasAsync(
      Domain.Entities.Reservations.Reservation reservation,
      List<InspectionExtraDto>? reqExtras,
      Guid userId,
      CancellationToken token)
  {
    if (reqExtras is null) return;

    var groupedReq = reqExtras
        .GroupBy(x => x.ExtraId)
        .Select(g => new { ExtraId = g.Key, Quantity = g.Sum(x => x.Quantity) })
        .ToDictionary(x => x.ExtraId, x => x.Quantity);

    var existingById = reservation.Extras.ToDictionary(e => e.ExtraId);

    foreach (var (extraId, existingExtra) in existingById)
    {
      if (!groupedReq.ContainsKey(extraId))
      {
        var extra = await _extraRepo.FirstOrDefaultAsync(x => x.Id == extraId, token, isTrackingActive: true);
        extra?.IncreaseStock(existingExtra.Quantity);
        reservation.RemoveExtra(extraId, userId);
      }
    }

    foreach (var (extraId, targetQty) in groupedReq)
    {
      if (!existingById.TryGetValue(extraId, out var existingExtra))
      {
        var extra = await _extraRepo.FirstOrDefaultAsync(x => x.Id == extraId, token, isTrackingActive: true);
        if (extra == null || !extra.IsInStock())
          throw new DomainValidationException($"Seçilen ekstra stokta yok veya bulunamadı: {extraId}");

        var reservationExtra = new ReservationExtra(
            reservationId: reservation.Id,
            extraId: extra.Id,
            unitPrice: extra.Price,
            quantity: targetQty,
            rentalDayCount: reservation.PlannedDays,
            priceType: extra.PriceType,
            createdBy: userId);

        reservationExtra.SetExtra(extra);
        reservation.AddExtra(reservationExtra, userId);
        extra.DecreaseStock(targetQty);
      }
      else if (existingExtra.Quantity != targetQty)
      {
        var diff = targetQty - existingExtra.Quantity;
        var extra = await _extraRepo.FirstOrDefaultAsync(x => x.Id == extraId, token, isTrackingActive: true);
        if (extra != null)
        {
          if (diff > 0) extra.DecreaseStock(diff);
          else extra.IncreaseStock(-diff);
        }

        existingExtra.UpdateQuantity(targetQty, userId);
      }
    }
  }
}