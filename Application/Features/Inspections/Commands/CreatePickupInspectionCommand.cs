using Application.Behaviors;
using Application.Features.Inspections.Dto;
using Application.Features.Reservations.Dto;
using Domain.Entities.Extras;
using Domain.Entities.Rentals;
using Domain.Entities.Reservations;
using Domain.Entities.Reservations.Form;
using Domain.Entities.Vehicles;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.Repositories.Extras;
using Domain.Repositories.Vehicles;
using FluentValidation;
using GenericRepository;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TS.Result;

namespace Application.Features.Inspections.Commands;

[Permission("Inspections.Create")]
public sealed record CreatePickupInspectionCommand(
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

public sealed class CreatePickupInspectionCommandValidator : AbstractValidator<CreatePickupInspectionCommand>
{
  public CreatePickupInspectionCommandValidator()
  {
    RuleFor(x => x)
        .Must(x => x.RentalId.HasValue || x.ReservationId.HasValue)
        .WithMessage("Ekspertiz bir Rezervasyona veya Kiralamaya bağlı olmalıdır!");

    RuleFor(x => x)
        .Must(x => !(x.RentalId.HasValue && x.ReservationId.HasValue))
        .WithMessage("Ekspertiz aynı anda hem Rezervasyona hem Kiralamaya bağlanamaz!");

    RuleFor(x => x.Kilometer)
        .GreaterThanOrEqualTo(0)
        .WithMessage("Kilometre negatif olamaz!");

    RuleFor(x => x.FuelLevel)
        .InclusiveBetween(0, 100)
        .WithMessage("Yakıt seviyesi 0-100 arasında olmalıdır!");
  }
}

public sealed class CreatePickupInspectionCommandHandler(
    IRentalRepository _rentalRepo,
    IVehicleRepository _vehicleRepo,
    IReservationRepository _reservationRepo,
    IExtraRepository _extraRepo,
    IUserRepository _userRepo,
    IConfiguration _config,
    IUnitOfWork _unit,
    ILogger<CreatePickupInspectionCommandHandler> _logger
) : IRequestHandler<CreatePickupInspectionCommand, Result<Guid>>
{
  public async Task<Result<Guid>> Handle(CreatePickupInspectionCommand _req, CancellationToken _token)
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

        if (rental.PickupInspection is not null)
          return Result<Guid>.Failure(400, "Bu kiralamanın teslimat ekspertizi zaten kaydedilmiş!");

        if (rental.Status != RentalStatus.Pending)
          return Result<Guid>.Failure(400, $"Bu kiralama '{rental.Status}' durumunda, teslimat yapılamaz!");

        inspection = BuildPickupInspection(
            () => VehicleInspection.CreatePickupForRental(
                rentalId: rental.Id,
                kilometer: _req.Kilometer,
                fuelLevel: _req.FuelLevel,
                notes: _req.Notes,
                createdBy: userId),
            _req,
            userId);

        await SyncExtrasAsync(rental, _req.Extras, userId, _token);

        rental.AddInspection(inspection);
        rental.Activate(userId, nowUtc, nowUtc);
        vehicleId = rental.VehicleId;
      }
      else if (_req.ReservationId.HasValue)
      {
        var reservation = await _reservationRepo.GetReservationWithDetailsAsync(_req.ReservationId.Value, _token);
        if (reservation == null) return Result<Guid>.Failure(404, "Rezervasyon bulunamadı!");

        if (reservation.PickupInspection is not null)
          return Result<Guid>.Failure(400, "Bu rezervasyonun teslimat ekspertizi zaten kaydedilmiş!");

        inspection = BuildPickupInspection(
            () => VehicleInspection.CreatePickupForReservation(
                reservationId: reservation.Id,
                kilometer: _req.Kilometer,
                fuelLevel: _req.FuelLevel,
                notes: _req.Notes,
                createdBy: userId),
            _req,
            userId);

        await SyncReservationExtrasAsync(reservation, _req.Extras, userId, _token);

        reservation.AddInspection(inspection);
        reservation.MarkAsActive(nowUtc, userId, utcNow: nowUtc);
        vehicleId = reservation.VehicleId;
      }
      else
      {
        return Result<Guid>.Failure(400, "RentalId veya ReservationId zorunludur!");
      }

      var vehicle = await _vehicleRepo.GetByIdAsync(vehicleId, _token);
      if (vehicle != null && vehicle.Status == VehicleStatus.Available)
      {
        vehicle.Rent();
        _vehicleRepo.Update(vehicle);
      }

      await _unit.SaveChangesAsync(_token);
      return Result<Guid>.Succeed(inspection.Id);
    }
    catch (DbUpdateConcurrencyException ex)
    {
      var details = string.Join(" | ", ex.Entries.Select(e =>
          $"{e.Metadata.ClrType.Name} (State: {e.State}, Id: {e.Property("Id").CurrentValue})"));
      _logger.LogWarning(ex, "Teslimat ekspertizi concurrency hatası. Details={Details}", details);
      return Result<Guid>.Failure(409, $"Eşzamanlılık (Concurrency) hatası: {details}");
    }
    catch (DomainValidationException ex)
    {
      return Result<Guid>.Failure(400, ex.Message);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, "Teslimat ekspertizi kaydedilirken hata oluştu. RentalId={RentalId}, ReservationId={ReservationId}",
          _req.RentalId, _req.ReservationId);
      return Result<Guid>.Failure(500, "Ekspertiz kaydedilirken hata oluştu.");
    }
  }

  private Guid ResolveUserId()
  {
    var userId = _userRepo.GetCurrentUserId();
    if (userId != Guid.Empty) return userId;

    var adminId = _config["SeedData:AdminUserId"];
    return Guid.TryParse(adminId, out var parsed) ? parsed : Guid.Empty;
  }

  private static VehicleInspection BuildPickupInspection(
      Func<VehicleInspection> factory,
      CreatePickupInspectionCommand req,
      Guid userId)
  {
    var inspection = factory();

    if (req.Damages is not null)
    {
      foreach (var d in req.Damages)
      {
        inspection.AddDamage(new VehicleDamage(
            inspection.Id, d.Location, d.Severity, d.Description, d.PhotoUrl,
            userId, d.IsPreExisting, d.EstimatedCost), userId);
      }
    }

    if (req.Photos is not null)
    {
      foreach (var p in req.Photos)
      {
        inspection.AddPhoto(new InspectionPhoto(
            inspection.Id, p.Category, p.PhotoUrl,
            userId, p.Caption, p.SortOrder), userId);
      }
    }

    if (!string.IsNullOrWhiteSpace(req.CustomerSignatureBase64))
      inspection.SetSignature(req.CustomerSignatureBase64, userId);

    if (!string.IsNullOrWhiteSpace(req.VideoUrl))
      inspection.SetVideoUrl(req.VideoUrl, userId);

    return inspection;
  }

  private async Task SyncExtrasAsync(
      Rental rental,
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
      Reservation reservation,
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
        var extra = await _extraRepo.FirstOrDefaultAsync(x => x.Id == extraId, _tokenOr(token), isTrackingActive: true);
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

    static CancellationToken _tokenOr(CancellationToken t) => t;
  }
}