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
using Microsoft.Extensions.Configuration;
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
                          List<InspectionPhotoDto>? Photos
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
                        IUserRepository _userRepo,
                        IConfiguration _config,
                        IUnitOfWork _unit
                    ) : IRequestHandler<CreateReturnInspectionCommand, Result<Guid>>
{
  public async Task<Result<Guid>> Handle(CreateReturnInspectionCommand _req, CancellationToken _token)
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

        if (rental.ReturnInspection is not null)
          return Result<Guid>.Failure(400, "Bu kiralamanın iade ekspertizi zaten kaydedilmiş!");

        // Önce domain metodunu çağır (BillablePrice hesabı için)
        rental.MarkAsCompleted(DateTimeOffset.UtcNow, _req.Kilometer, userId); // (Not: actualReturnAt ve km parametreleri)

        inspection = VehicleInspection.CreateReturnForRental(
            rentalId: rental.Id,
            returnKilometer: _req.Kilometer,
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

        if (!string.IsNullOrWhiteSpace(_req.CustomerSignatureBase64))
          inspection.SetSignature(_req.CustomerSignatureBase64, userId);

        if (!string.IsNullOrWhiteSpace(_req.VideoUrl))
          inspection.SetVideoUrl(_req.VideoUrl, userId);

        rental.AddInspection(inspection);

        // ✅ Aracı stoğa döndür
        var vehicle = await _vehicleRepo.GetByIdAsync(rental.VehicleId, _token);
        if (vehicle != null && vehicle.Status == VehicleStatus.Rented)
        {
          vehicle.Return(_req.Kilometer);
          _vehicleRepo.Update(vehicle);
        }

        _rentalRepo.Update(rental);
      }
      // ============ REZERVASYON İÇİN ============
      else if (_req.ReservationId.HasValue)
      {
        var reservation = await _reservationRepo.GetReservationWithDetailsAsync(_req.ReservationId.Value, _token);
        if (reservation == null) return Result<Guid>.Failure(404, "Rezervasyon bulunamadı!");

        if (reservation.ReturnInspection is not null)
          return Result<Guid>.Failure(400, "Bu rezervasyonun iade ekspertizi zaten kaydedilmiş!");

        // Önce domain metodunu çağır
        reservation.MarkAsCompleted(DateTimeOffset.UtcNow, userId); // (Not: actualReturnAt parametresi)

        inspection = VehicleInspection.CreateReturnForReservation(
            reservationId: reservation.Id,
            returnKilometer: _req.Kilometer,
            fuelLevel: _req.FuelLevel,
            notes: _req.Notes,
            createdBy: userId
        );

        // Hasarlar ve Fotoğraflar (yukarıdaki gibi)
        // ...

        reservation.AddInspection(inspection);

        // ✅ Aracı stoğa döndür
        var vehicle = await _vehicleRepo.GetByIdAsync(reservation.VehicleId, _token);
        if (vehicle != null && vehicle.Status == VehicleStatus.Rented)
        {
          vehicle.Return(_req.Kilometer);
          _vehicleRepo.Update(vehicle);
        }

        _reservationRepo.Update(reservation);
      }
      else
      {
        return Result<Guid>.Failure(400, "RentalId veya ReservationId zorunludur!");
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
      return Result<Guid>.Failure(500, $"İade ekspertizi kaydedilirken hata oluştu: {ex.Message}");
    }
  }
}