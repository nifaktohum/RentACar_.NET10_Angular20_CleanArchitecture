using Application.Behaviors;
using Application.Features.Rentals.Dto;
using Domain.Entities.Reservations.Form;
using Domain.Entities.Vehicles;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.Repositories.Vehicles;
using FluentValidation;
using GenericRepository;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TS.Result;

namespace Application.Features.Inspections.Commands;

[Permission("Inspections.Create")]
// ==================== COMMAND ====================
public sealed record CreatePickupInspectionCommand(
                        Guid? RentalId,
                        Guid? ReservationId,
                        int Kilometer,
                        int FuelLevel,
                        string? Notes,
                        string? CustomerSignatureBase64,
                        string? VideoUrl,
                        List<DamageDto>? Damages,
                        List<InspectionPhotoDto>? Photos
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
// ==================== HANDLER ====================
public sealed class CreatePickupInspectionCommandHandler(
                        IRentalRepository _rentalRepo,
                        IVehicleRepository _vehicleRepo,
                        IReservationRepository _reservationRepo,
                        IUserRepository _userRepo,
                        IConfiguration _config,
                        IUnitOfWork _unit
                    ) : IRequestHandler<CreatePickupInspectionCommand, Result<Guid>>
{
  public async Task<Result<Guid>> Handle(CreatePickupInspectionCommand _req, CancellationToken _token)
  {
    try
    {
      var userId = _userRepo.GetCurrentUserId();
      if (userId == Guid.Empty) userId = Guid.Parse(_config["SeedData:AdminUserId"]!);

      VehicleInspection inspection;

      // ============ RENTAL ============
      if (_req.RentalId.HasValue)
      {
        var rental = await _rentalRepo.GetRentalWithDetailsAsync(_req.RentalId.Value, _token);
        if (rental == null) return Result<Guid>.Failure(404, "Kiralama bulunamadı!");

        // Daha önce teslimat ekspertizi var mı?
        if (rental.PickupInspection is not null)
          return Result<Guid>.Failure(400, "Bu kiralamanın teslimat ekspertizi zaten kaydedilmiş!");

        inspection = VehicleInspection.CreatePickupForRental(
            rentalId: rental.Id,
            kilometer: _req.Kilometer,
            fuelLevel: _req.FuelLevel,
            notes: _req.Notes,
            createdBy: userId
        );

        // Hasarlar
        if (_req.Damages is not null)
        {
          foreach (var d in _req.Damages)
          {
            inspection.AddDamage(new VehicleDamage(
                inspection.Id, d.Location, d.Severity, d.Description, d.PhotoUrl,
                userId, d.IsPreExisting, d.EstimatedCost), userId);
          }
        }

        // Fotoğraflar
        if (_req.Photos is not null)
        {
          foreach (var p in _req.Photos)
          {
            inspection.AddPhoto(new InspectionPhoto(
                inspection.Id, p.Category, p.PhotoUrl,
                userId, p.Caption, p.SortOrder), userId);
          }
        }

        // İmza ve Video
        if (!string.IsNullOrWhiteSpace(_req.CustomerSignatureBase64))
          inspection.SetSignature(_req.CustomerSignatureBase64, userId);

        if (!string.IsNullOrWhiteSpace(_req.VideoUrl))
          inspection.SetVideoUrl(_req.VideoUrl, userId);

        rental.AddInspection(inspection);

        var vehicle = await _vehicleRepo.GetByIdAsync(rental.VehicleId, _token);
        if (vehicle != null && vehicle.Status == VehicleStatus.Available)
        {
          vehicle.Rent();
          _vehicleRepo.Update(vehicle);
        }

        // _rentalRepo.Update(rental);
      }
      // ============ REZERVASYON İÇİN ============
      else if (_req.ReservationId.HasValue)
      {
        var reservation = await _reservationRepo.GetReservationWithDetailsAsync(_req.ReservationId.Value, _token);
        if (reservation == null) return Result<Guid>.Failure(404, "Rezervasyon bulunamadı!");

        if (reservation.PickupInspection is not null)
          return Result<Guid>.Failure(400, "Bu rezervasyonun teslimat ekspertizi zaten kaydedilmiş!");

        inspection = VehicleInspection.CreatePickupForReservation(
            reservationId: reservation.Id,
            kilometer: _req.Kilometer,
            fuelLevel: _req.FuelLevel,
            notes: _req.Notes,
            createdBy: userId
        );

        if (_req.Damages is not null)
        {
          foreach (var d in _req.Damages)
          {
            inspection.AddDamage(new VehicleDamage(
                inspection.Id, d.Location, d.Severity, d.Description, d.PhotoUrl,
                userId, d.IsPreExisting, d.EstimatedCost), userId);
          }
        }

        if (_req.Photos is not null)
        {
          foreach (var p in _req.Photos)
          {
            inspection.AddPhoto(new InspectionPhoto(
                inspection.Id, p.Category, p.PhotoUrl,
                userId, p.Caption, p.SortOrder), userId);
          }
        }

        if (!string.IsNullOrWhiteSpace(_req.CustomerSignatureBase64))
          inspection.SetSignature(_req.CustomerSignatureBase64, userId);

        if (!string.IsNullOrWhiteSpace(_req.VideoUrl))
          inspection.SetVideoUrl(_req.VideoUrl, userId);

        reservation.AddInspection(inspection);
        // _reservationRepo.Update(reservation);
      }
      else
      {
        return Result<Guid>.Failure(400, "RentalId veya ReservationId zorunludur!");
      }

      await _unit.SaveChangesAsync(_token);

      return Result<Guid>.Succeed(inspection.Id);
    }
    catch (DbUpdateConcurrencyException ex)
    {
      var details = string.Join(" | ", ex.Entries.Select(e =>
          $"{e.Metadata.ClrType.Name} (State: {e.State}, Id: {e.Property("Id").CurrentValue})"));

      return Result<Guid>.Failure(409, $"Eşzamanlılık (Concurrency) hatası: {details}");
    }
    catch (DomainValidationException ex)
    {
      return Result<Guid>.Failure(400, ex.Message);
    }
    catch (Exception ex)
    {
      return Result<Guid>.Failure(500, $"Ekspertiz kaydedilirken hata oluştu: {ex.Message}");
    }
  }
}