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

namespace Application.Features.Rentals.Commands;

[Permission("Rentals.Update")]
public sealed record CompleteRentalCommand(
                          Guid RentalId,
                          DateTimeOffset ActualReturnAt,
                          int ReturnKilometer,
                          RentalInspectionDto? Inspection
                      ) : IRequest<Result<bool>>;

public sealed class CompleteRentalCommandValidator : AbstractValidator<CompleteRentalCommand>
{
  public CompleteRentalCommandValidator()
  {
    RuleFor(x => x.RentalId).NotEmpty().WithMessage("Kiralama ID zorunludur!");
    RuleFor(x => x.ActualReturnAt).NotEmpty().WithMessage("İade zamanı zorunludur!");
    RuleFor(x => x.ReturnKilometer).GreaterThanOrEqualTo(0).WithMessage("İade kilometresi geçersiz!");
  }
}


public sealed class CompleteRentalCommandHandler(
                        IRentalRepository _rentalRepo,
                        IVehicleRepository _vehicleRepo,
                        IUserRepository _userRepo,
                        IConfiguration _config,
                        IUnitOfWork _unit
                    ) : IRequestHandler<CompleteRentalCommand, Result<bool>>
{
  public async Task<Result<bool>> Handle(CompleteRentalCommand _req, CancellationToken _token)
  {
    try
    {
      // 1. Kiralamayı bul (Extras ile birlikte, çünkü BillablePrice hesabı için lazım)
      var rental = await _rentalRepo.GetRentalWithDetailsAsync(_req.RentalId, _token);
      if (rental == null) return Result<bool>.Failure("Kiralama bulunamadı!");

      // 2. User ID
      var userId = _userRepo.GetCurrentUserId();
      if (userId == Guid.Empty) userId = Guid.Parse(_config["SeedData:AdminUserId"]!);

      // 3. Domain metodu (İade zamanı ve km kontrolü, BillablePrice hesabı içeride)
      rental.MarkAsCompleted(_req.ActualReturnAt, _req.ReturnKilometer, userId);

      // 4. ✅ Ekspertiz Tutanağını Oluştur (Check-in)
      if (_req.Inspection is not null)
      {
        var returnInspection = VehicleInspection.CreateReturnForRental(
            rentalId: rental.Id,
            returnKilometer: _req.Inspection.Kilometer,
            fuelLevel: _req.Inspection.FuelLevel,
            notes: _req.Inspection.Notes,
            createdBy: userId
        );

        if (_req.Inspection.Damages is not null)
        {
          foreach (var d in _req.Inspection.Damages)
          {
            returnInspection.AddDamage(new VehicleDamage(
                returnInspection.Id, d.Location, d.Severity, d.Description, d.PhotoUrl, userId, d.IsPreExisting, d.EstimatedCost), userId);
          }
        }

        if (_req.Inspection.Photos is not null)
        {
          foreach (var p in _req.Inspection.Photos)
          {
            returnInspection.AddPhoto(new InspectionPhoto(
                returnInspection.Id, p.Category, p.PhotoUrl, userId, p.Caption, p.SortOrder), userId);
          }
        }

        if (!string.IsNullOrWhiteSpace(_req.Inspection.CustomerSignatureBase64))
          returnInspection.SetSignature(_req.Inspection.CustomerSignatureBase64, userId);

        if (!string.IsNullOrWhiteSpace(_req.Inspection.VideoUrl))
          returnInspection.SetVideoUrl(_req.Inspection.VideoUrl, userId);

        rental.AddInspection(returnInspection);
      }


      // 4,5. Aracı bul ve stoğa döndür
      var vehicle = await _vehicleRepo.GetByIdAsync(rental.VehicleId, _token);
      if (vehicle == null) return Result<bool>.Failure("Araç bulunamadı!");

      if (vehicle.Status == VehicleStatus.Rented)
      {
        vehicle.Return(_req.ReturnKilometer);
        _vehicleRepo.Update(vehicle);
      }

      // 5. Kaydet
      _rentalRepo.Update(rental);
      await _unit.SaveChangesAsync(_token);

      return Result<bool>.Succeed(true);
    }
    catch (DomainValidationException ex)
    {
      return Result<bool>.Failure(400, ex.Message);
    }
    catch (Exception ex)
    {
      return Result<bool>.Failure($"Kiralama tamamlanırken hata oluştu: {ex.Message}");
    }
  }
}