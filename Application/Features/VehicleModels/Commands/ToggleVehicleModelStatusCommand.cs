using System.Security.Cryptography.X509Certificates;
using Application.Behaviors;
using Application.Features.VehicleModels.Specifications;
using Application.Features.Vehicles.Specifications;
using Domain.Entities.Vehicles;
using Domain.Exceptions;
using Domain.Repositories.Vehicles;
using FluentValidation;
using GenericRepository;
using MediatR;
using Microsoft.Extensions.Logging;
using TS.Result;

namespace Application.Features.VehicleModels.Commands;

[Permission("VehicleModels.Update")]
public sealed record ToggleVehicleModelStatusCommand(Guid Id) : IRequest<Result<Unit>>;

public sealed class ToggleVehicleModelStatusCommandValidator : AbstractValidator<ToggleVehicleModelStatusCommand>
{
  public ToggleVehicleModelStatusCommandValidator()
  {
    RuleFor(x => x.Id)
        .NotEmpty().WithMessage("Araç modeli ID boş olamaz!");
  }
}

public sealed class ToggleVehicleModelStatusCommandHandler(
    IVehicleModelRepository _vehicleModelRepo,
    IUnitOfWork _unit,
    ILogger<ToggleVehicleModelStatusCommandHandler> _logger
) : IRequestHandler<ToggleVehicleModelStatusCommand, Result<Unit>>
{
  public async Task<Result<Unit>> Handle(ToggleVehicleModelStatusCommand _req, CancellationToken _token)
  {
    try
    {
      // Vehicles include'lu specification
      var spec = new GetVehicleModelWithVehiclesSpecification(_req.Id);
      var model = await _vehicleModelRepo.FirstOrDefaultAsync(x => x.Id == _req.Id && !x.IsDeleted, _token);

      if (model is null)
        return Result<Unit>.Failure(404, "Araç modeli bulunamadı!");

      // ✅ Pasife çekilecekse kirada / bakımda / hizmet dışı araç varsa engelle
      if (model.IsActive)
      {
        var blockingVehicles = model.Vehicles
            .Where(v => !v.IsDeleted &&
                        (v.Status == VehicleStatus.Rented ||
                         v.Status == VehicleStatus.Maintenance ||
                         v.Status == VehicleStatus.OutOfService))
            .ToList();

        if (blockingVehicles.Any())
        {
          var statuses = string.Join(", ", blockingVehicles
              .Select(v => v.Status.ToString())
              .Distinct());

          _logger.LogWarning(
              "⚠️ VehicleModel pasife çekilemedi. Kirada/bakımda araç var. ModelId: {ModelId}, Engeller: {Statuses}",
              _req.Id, statuses);

          return Result<Unit>.Failure(400,
              $"Bu modele ait {blockingVehicles.Count} araç şu anda kirada/bakımda ({statuses}). " +
              "Önce araçların durumunu düzeltin!");
        }
      }

      // Toggle — BaseEntity'deki metoda göre (aşağıya bak)
      if (model.IsActive)
        model.Deactivate();
      else
        model.Activate();

      _vehicleModelRepo.Update(model);
      await _unit.SaveChangesAsync(_token);

      _logger.LogInformation(
          "✅ VehicleModel durumu değiştirildi. Id: {Id}, Yeni Durum: {Status}",
          model.Id, model.IsActive ? "Aktif" : "Pasif");

      return Result<Unit>.Succeed(Unit.Value);
    }
    catch (DomainValidationException ex)
    {
      return Result<Unit>.Failure(400, ex.Message);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, "❌ VehicleModel durumu değiştirilirken hata. Id: {Id}", _req.Id);
      return Result<Unit>.Failure(500, $"Bir hata oluştu: {ex.Message}");
    }
  }
}