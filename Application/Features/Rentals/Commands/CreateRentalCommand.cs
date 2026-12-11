using Application.Behaviors;
using Application.Features.Extras.Dto;
using Application.Services;
using Domain.Entities.Branchs;
using Domain.Entities.Extras;
using Domain.Entities.Protection;
using Domain.Entities.Rentals;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.Repositories.Extras;
using Domain.Repositories.Protection;
using Domain.Repositories.Vehicles;
using FluentValidation;
using GenericRepository;
using MediatR;
using Microsoft.Extensions.Configuration;
using TS.Result;

namespace Application.Features.Rentals.Commands;

[Permission("Rentals.Create")]
public sealed record CreateRentalCommand(
    Guid CustomerId,
    Guid VehicleId,
    Guid PickupBranchId,
    Guid? ReturnBranchId,
    DateTimeOffset? StartDate,
    DateTimeOffset EndDate,
    string? Notes,
    Guid? ProtectionPackageId,
    List<CreateRentalExtraDto> Extras,
    string PaymentId
) : IRequest<Result<Guid>>;

public sealed class CreateRentalCommandValidator : AbstractValidator<CreateRentalCommand>
{
  public CreateRentalCommandValidator()
  {
    RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Müşteri ID zorunludur!");
    RuleFor(x => x.VehicleId).NotEmpty().WithMessage("Araç ID zorunludur!");
    RuleFor(x => x.PickupBranchId).NotEmpty().WithMessage("Alış şubesi zorunludur!");
    RuleFor(x => x.StartDate).LessThan(x => x.EndDate).When(x => x.StartDate.HasValue).WithMessage("Başlangıç tarihi bitiş tarihinden önce olmalıdır!");
    RuleFor(x => x.EndDate).NotEmpty().WithMessage("Bitiş tarihi zorunludur!");
    RuleFor(x => x.PaymentId).NotEmpty().WithMessage("Ödeme ID zorunludur!");
    RuleFor(x => x.ProtectionPackageId).Must(id => id == null || id != Guid.Empty).WithMessage("Geçersiz koruma paketi ID!");
    RuleForEach(x => x.Extras).ChildRules(extra =>
    {
      extra.RuleFor(e => e.Quantity).GreaterThan(0).WithMessage("Ekstra miktarı 0'dan büyük olmalıdır!");
    });
  }
}

public sealed class CreateRentalCommandHandler(
    ICustomerRepository _customerRepo,
    IVehicleRepository _vehicleRepo,
    IProtectionPackageRepository _packageRepo,
    IExtraRepository _extraRepo,
    IRentalRepository _rentalRepo,
    IRentalNumberGenerator _rentalNumberGenerator,
    IUserRepository _userRepo,
    IBranchRepository _branchRepo,
    IConfiguration _config,
    IUnitOfWork _unit
) : IRequestHandler<CreateRentalCommand, Result<Guid>>
{
  public async Task<Result<Guid>> Handle(CreateRentalCommand _req, CancellationToken _token)
  {
    try
    {
      // 1. Müşteri Kontrolü
      var customer = await _customerRepo.GetByExpressionAsync(c => c.Id == _req.CustomerId, _token);
      if (customer == null) throw new DomainValidationException("Müşteri bulunamadı!");
      if (!customer.CanRent()) throw new DomainValidationException("Müşteri araç kiralamak için uygun değil!");

      // 2. Araç Kontrolü
      var vehicle = await _vehicleRepo.GetVehicleWithDetailsAsync(_req.VehicleId, _token);
      if (vehicle == null) throw new DomainValidationException("Araç bulunamadı!");
      if (!vehicle.CanBeReservedNow) throw new DomainValidationException("Araç şu anda kiralama için uygun değil!");

      // 3. Alış Şubesi Kontrolü
      var pickupBranch = await _branchRepo.GetByExpressionAsync(b => b.Id == _req.PickupBranchId, _token);
      if (pickupBranch == null) throw new DomainValidationException("Alış şubesi bulunamadı!");

      // 4. İade Şubesi Kontrolü
      Branch? returnBranch = null;
      if (_req.ReturnBranchId.HasValue)
      {
        returnBranch = await _branchRepo.GetByExpressionAsync(b => b.Id == _req.ReturnBranchId.Value, _token);
        if (returnBranch is null) throw new DomainValidationException("İade şubesi bulunamadı!");
      }

      // 4.5. Koruma Paketi (varsa)
      ProtectionPackage? selectedPackage = null;
      ProtectionPricing? selectedPricing = null;
      var startDate = _req.StartDate ?? DateTimeOffset.UtcNow;

      if (_req.ProtectionPackageId.HasValue)
      {
        selectedPackage = await _packageRepo.GetPackageWithDetailsAsync(_req.ProtectionPackageId.Value, _token);
        if (selectedPackage is null) throw new DomainValidationException("Koruma paketi bulunamadı!");
        if (!selectedPackage.IsActive || selectedPackage.IsDeleted) throw new DomainValidationException("Seçilen koruma paketi aktif değil!");

        selectedPricing = selectedPackage.Pricing
            .Where(p => p.IsActive && !p.IsDeleted && p.IsDefault)
            .Where(p => p.ValidityStart <= startDate && (!p.ValidityEnd.HasValue || p.ValidityEnd.Value >= startDate))
            .OrderByDescending(p => p.ValidityStart)
            .FirstOrDefault();

        if (selectedPricing is null) throw new DomainValidationException("Seçilen koruma paketi için kiralama tarihinde geçerli fiyat bulunamadı!");
      }

      // 5. Extraları Kontrol Et
      var extraIds = _req.Extras.Select(e => e.ExtraProductId).ToList();
      var extras = await _extraRepo.GetByIdsAsync(extraIds, _token);

      // 6. User ID
      var userId = _userRepo.GetCurrentUserId();
      if (userId == Guid.Empty) userId = Guid.Parse(_config["SeedData:AdminUserId"]!);

      // 7. Numara Üret
      var rentalNumber = await _rentalNumberGenerator.GenerateAsync(_token);

      // 8. Rental Oluştur
      var rental = new Rental(
          rentalNumber: rentalNumber,
          customerId: _req.CustomerId,
          vehicleId: _req.VehicleId,
          pickupBranchId: _req.PickupBranchId,
          returnBranchId: _req.ReturnBranchId,
          startDate: startDate,
          endDate: _req.EndDate,
          dailyPrice: vehicle.DailyPrice,
          notes: _req.Notes,
          createdBy: userId,
          isFullPaymentPaid: true
      );

      // 9. Navigation property'leri set et
      rental.SetVehicle(vehicle);
      rental.SetPaymentId(_req.PaymentId);

      // 10. Extraları Ekle & Stok Düş
      foreach (var item in _req.Extras)
      {
        var extra = extras.FirstOrDefault(e => e.Id == item.ExtraProductId);
        if (extra == null) throw new DomainValidationException($"Ekstra ürün bulunamadı! (ID: {item.ExtraProductId})");
        if (!extra.IsInStock()) throw new DomainValidationException($"{extra.Name} stokta yok!");

        var rentalExtra = new RentalExtra(
            rentalId: rental.Id,
            extraId: extra.Id,
            unitPrice: extra.Price,
            quantity: item.Quantity,
            rentalDayCount: rental.TotalDays,
            priceType: extra.PriceType,
            createdBy: userId
        );

        rental.AddExtra(rentalExtra, userId);
        extra.DecreaseStock(item.Quantity);
      }

      // 10.5. Koruma Paketini Ekle
      if (selectedPackage is not null && selectedPricing is not null)
      {
        rental.SetProtectionPackage(selectedPackage, selectedPricing);
      }

      // ❌ 10.6. Ekspertiz bloğu KALDIRILDI
      // ❌ 11. vehicle.Rent() KALDIRILDI

      // 12. Kaydet (Araç hala "Available" durumunda, ekspertiz kaydedilmedi)
      await _rentalRepo.AddAsync(rental, _token);
      await _unit.SaveChangesAsync(_token);

      return Result<Guid>.Succeed(rental.Id);
    }
    catch (DomainValidationException ex)
    {
      return Result<Guid>.Failure(ex.Message);
    }
    catch (Exception ex)
    {
      return Result<Guid>.Failure($"Kiralama oluşturulurken hata oluştu: {ex.Message}");
    }
  }
}