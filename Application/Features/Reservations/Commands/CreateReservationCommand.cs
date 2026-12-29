using Application.Behaviors;
using Application.Features.Reservations.Dto.Requests;
using Application.Features.Reservations.Specifications;
using Application.Services;
using Domain.Entities.Extras;
using Domain.Entities.Protection;
using Domain.Entities.Reservations;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.Repositories.Extras;
using Domain.Repositories.Protection;
using Domain.Repositories.Vehicles;
using FluentValidation;
using GenericRepository;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TS.Result;

namespace Application.Features.Reservations.Commands;

[Permission("Reservations.Create")]
public sealed record CreateReservationCommand(
    Guid CustomerId,
    Guid VehicleId,
    Guid PickupBranchId,
    Guid? ReturnBranchId,
    DateTimeOffset PlannedStartDate,
    DateTimeOffset PlannedEndDate,
    string? Notes,
    Guid? ProtectionPackageId,
    List<CreateReservationExtraDto>? Extras
) : IRequest<Result<Guid>>;

public sealed class CreateReservationCommandValidator : AbstractValidator<CreateReservationCommand>
{
  public CreateReservationCommandValidator()
  {
    RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Müşteri ID zorunludur!");
    RuleFor(x => x.VehicleId).NotEmpty().WithMessage("Araç ID zorunludur!");
    RuleFor(x => x.PickupBranchId).NotEmpty().WithMessage("Alış şubesi zorunludur!");

    RuleFor(x => x.ProtectionPackageId)
        .Must(id => id is null || id != Guid.Empty)
        .WithMessage("Geçersiz koruma paketi ID!");

    RuleFor(x => x.PlannedStartDate)
        .LessThan(x => x.PlannedEndDate)
        .WithMessage("Başlangıç tarihi bitiş tarihinden önce olmalıdır!");

    RuleForEach(x => x.Extras).ChildRules(extra =>
    {
      extra.RuleFor(e => e.ExtraProductId)
          .NotEmpty().WithMessage("Extra ürün ID zorunludur!");

      extra.RuleFor(e => e.Quantity)
          .GreaterThan(0).WithMessage("Extra miktarı 0'dan büyük olmalıdır!");
    });

    RuleFor(x => x.Notes)
        .MaximumLength(1000).WithMessage("Notlar en fazla 1000 karakter olabilir!");
  }
}

public sealed class CreateReservationCommandHandler(
    ICustomerRepository _customerRepo,
    IVehicleRepository _vehicleRepo,
    IReservationRepository _reservationRepo,
    IProtectionPackageRepository _packageRepo,
    IExtraRepository _extraRepo,
    IReservationNumberGenerator _reservationNumberGenerator,
    IUserRepository _userRepo,
    IConfiguration _config,
    IUnitOfWork _unit,
    ILogger<CreateReservationCommandHandler> _logger
) : IRequestHandler<CreateReservationCommand, Result<Guid>>
{
  public async Task<Result<Guid>> Handle(CreateReservationCommand _req, CancellationToken _token)
  {
    try
    {
      var nowUtc = DateTimeOffset.UtcNow;

      // 1. Müşteri Kontrolü
      var customer = await _customerRepo.GetByExpressionAsync(c => c.Id == _req.CustomerId, _token);
      if (customer == null)
        return Result<Guid>.Failure(404, "Müşteri bulunamadı!");

      if (!customer.CanRent())
        return Result<Guid>.Failure(400, "Müşteri araç kiralamak için uygun değil!");

      // 2. Araç Kontrolü
      var vehicle = await _vehicleRepo.GetVehicleWithDetailsAsync(_req.VehicleId, _token);
      if (vehicle == null)
        return Result<Guid>.Failure(404, "Araç bulunamadı!");

      if (!vehicle.CanBeReservedNow)
        return Result<Guid>.Failure(400, "Araç şu anda rezervasyon için uygun değil!");

      // 3. Tarih Çakışma Kontrolü
      var conflictSpec = new ConflictingReservationsSpecification(_req.VehicleId, _req.PlannedStartDate, _req.PlannedEndDate);
      var conflicts = await _reservationRepo.GetAsync(conflictSpec, _token);
      if (conflicts.Any())
        return Result<Guid>.Failure(400, "Araç bu tarih aralığında müsait değil!");

      // 4. Ekstraları Grupla ve Yükle
      var groupedExtras = (_req.Extras ?? [])
          .GroupBy(e => e.ExtraProductId)
          .Select(g => new { ExtraProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
          .ToList();

      var extraIds = groupedExtras.Select(e => e.ExtraProductId).ToList();
      var extras = extraIds.Count > 0
          ? await _extraRepo.GetByIdsAsync(extraIds, _token)
          : [];

      // 4.5 Koruma Paketi (varsa)
      ProtectionPackage? selectedPackage = null;
      ProtectionPricing? selectedPricing = null;

      if (_req.ProtectionPackageId.HasValue)
      {
        selectedPackage = await _packageRepo.GetPackageWithDetailsAsync(_req.ProtectionPackageId.Value, _token);
        if (selectedPackage is null)
          return Result<Guid>.Failure(404, "Koruma paketi bulunamadı!");

        if (!selectedPackage.IsActive || selectedPackage.IsDeleted)
          return Result<Guid>.Failure(400, "Seçilen koruma paketi aktif değil!");

        var startUtc = _req.PlannedStartDate.ToUniversalTime();
        selectedPricing = selectedPackage.Pricing
            .Where(p => p.IsActive && !p.IsDeleted && p.IsDefault)
            .Where(p => p.ValidityStart <= startUtc &&
                        (!p.ValidityEnd.HasValue || p.ValidityEnd.Value >= startUtc))
            .OrderByDescending(p => p.ValidityStart)
            .FirstOrDefault();

        if (selectedPricing is null)
          return Result<Guid>.Failure(400, "Seçilen koruma paketi için rezervasyon tarihinde geçerli fiyat bulunamadı!");
      }

      // 5. User ID
      var userId = ResolveUserId();
      if (userId == Guid.Empty)
        return Result<Guid>.Failure(401, "Kullanıcı bilgisi doğrulanamadı!");

      // 6. Numara Üret
      var reservationNumber = await _reservationNumberGenerator.GenerateAsync(_token);

      // 7. Reservation Oluştur
      var reservation = new Reservation(
          reservationNumber: reservationNumber,
          customerId: _req.CustomerId,
          vehicleId: _req.VehicleId,
          pickupBranchId: _req.PickupBranchId,
          returnBranchId: _req.ReturnBranchId,
          plannedStartDate: _req.PlannedStartDate,
          plannedEndDate: _req.PlannedEndDate,
          dailyPrice: vehicle.DailyPrice,
          notes: _req.Notes,
          createdBy: userId,
          utcNow: nowUtc
      );

      reservation.SetVehicle(vehicle);

      // 8. Ekstraları Ekle & Stok Düş
      foreach (var item in groupedExtras)
      {
        var extra = extras.FirstOrDefault(e => e.Id == item.ExtraProductId);
        if (extra == null)
          return Result<Guid>.Failure(400, $"Ekstra ürün bulunamadı! (ID: {item.ExtraProductId})");

        if (!extra.IsInStock())
          return Result<Guid>.Failure(400, $"{extra.Name} stokta yok!");

        var reservationExtra = new ReservationExtra(
            reservationId: reservation.Id,
            extraId: extra.Id,
            unitPrice: extra.Price,
            quantity: item.Quantity,
            rentalDayCount: reservation.PlannedDays,
            priceType: extra.PriceType,
            createdBy: userId
        );

        reservationExtra.SetExtra(extra);
        reservation.AddExtra(reservationExtra, userId);
        extra.DecreaseStock(item.Quantity);
      }

      // 8.5 Koruma Paketini Ekle
      if (selectedPackage is not null && selectedPricing is not null)
      {
        reservation.SetProtectionPackage(selectedPackage, selectedPricing);
      }

      // 9. Kaydet
      await _reservationRepo.AddAsync(reservation, _token);
      await _unit.SaveChangesAsync(_token);

      return Result<Guid>.Succeed(reservation.Id);
    }
    catch (DomainValidationException ex)
    {
      return Result<Guid>.Failure(400, ex.Message);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, "Rezervasyon oluşturulurken hata oluştu. CustomerId={CustomerId}, VehicleId={VehicleId}",
          _req.CustomerId, _req.VehicleId);
      return Result<Guid>.Failure(500, "Rezervasyon oluşturulurken hata oluştu.");
    }
  }

  private Guid ResolveUserId()
  {
    var userId = _userRepo.GetCurrentUserId();
    if (userId != Guid.Empty) return userId;

    var adminId = _config["SeedData:AdminUserId"];
    return Guid.TryParse(adminId, out var parsed) ? parsed : Guid.Empty;
  }
}