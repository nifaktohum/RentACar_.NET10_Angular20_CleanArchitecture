using Application.Behaviors;
using Application.Features.Rentals.Specifications;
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

[Permission("Rentals.Cancel")]
public sealed record CancelRentalCommand(
                          Guid RentalId,
                          string Reason
                      ) : IRequest<Result<bool>>;
public sealed class CancelRentalCommandValidator : AbstractValidator<CancelRentalCommand>
{
  public CancelRentalCommandValidator()
  {
    RuleFor(x => x.RentalId).NotEmpty().WithMessage("Kiralama ID zorunludur!");
    RuleFor(x => x.Reason).NotEmpty().WithMessage("İptal sebebi zorunludur!")
        .MaximumLength(500).WithMessage("İptal sebebi en fazla 500 karakter olabilir!");
  }
}

public sealed class CancelRentalCommandHandler(
                        IRentalRepository _rentalRepo,
                        IVehicleRepository _vehicleRepo,
                        IUserRepository _userRepo,
                        IConfiguration _config,
                        IUnitOfWork _unit
                    ) : IRequestHandler<CancelRentalCommand, Result<bool>>
{
  public async Task<Result<bool>> Handle(CancelRentalCommand _req, CancellationToken _token)
  {
   try
   {
      // 1. Kiralamayı bul
      var rental = await _rentalRepo.GetFirstAsync(new RentalByIdSpecification(_req.RentalId), _token);
      if (rental == null) return Result<bool>.Failure("Kiralama bulunamadı!");

      // 2. User ID
      var userId = _userRepo.GetCurrentUserId();
      if (userId == Guid.Empty) userId = Guid.Parse(_config["SeedData:AdminUserId"]!);

      // 3. Domain metodu (Durum kontrolü içeride)
      rental.Cancel(_req.Reason, userId);

      // 4. Aracı serbest bırak (eğer kirada ise)
      var vehicle = await _vehicleRepo.GetByIdAsync(rental.VehicleId, _token);
      if (vehicle != null && vehicle.Status == VehicleStatus.Rented)
      {
        vehicle.Return(vehicle.CurrentKilometer);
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
      return Result<bool>.Failure($"Kiralama iptal edilirken hata oluştu: {ex.Message}");
    }
  }
}