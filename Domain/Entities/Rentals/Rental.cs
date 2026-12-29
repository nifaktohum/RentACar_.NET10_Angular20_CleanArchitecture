using Domain.Abstractions;
using Domain.Entities.Branchs;
using Domain.Entities.Customers;
using Domain.Entities.Extras;
using Domain.Entities.Protection;
using Domain.Entities.Reservations.Enum;
using Domain.Entities.Reservations.Form;
using Domain.Entities.Vehicles;
using Domain.Exceptions;

namespace Domain.Entities.Rentals;

public sealed class Rental : BaseEntity
{
  private readonly List<RentalExtra> _extras = new();
  private readonly List<VehicleInspection> _inspections = new();

  private Rental() : base(Guid.Empty)
  {
    RentalNumber = null!;
    Customer = null!;
    Vehicle = null!;
    PickupBranch = null!;
  }

  public Rental(
      string rentalNumber,
      Guid customerId,
      Guid vehicleId,
      Guid pickupBranchId,
      Guid? returnBranchId,
      DateTimeOffset startDate,
      DateTimeOffset endDate,
      decimal dailyPrice,
      string? notes,
      Guid createdBy,
      bool isFullPaymentPaid = true,
      DateTimeOffset? utcNow = null
  ) : base(createdBy)
  {
    if (string.IsNullOrWhiteSpace(rentalNumber))
      throw new DomainValidationException("Kiralama numarası boş olamaz!");

    if (customerId == Guid.Empty)
      throw new DomainValidationException("Müşteri bilgisi zorunludur!");

    if (vehicleId == Guid.Empty)
      throw new DomainValidationException("Araç bilgisi zorunludur!");

    if (pickupBranchId == Guid.Empty)
      throw new DomainValidationException("Alış şubesi zorunludur!");

    if (returnBranchId is { } retId && retId == Guid.Empty)
      throw new DomainValidationException("İade şubesi geçersizdir!");

    if (dailyPrice <= 0)
      throw new DomainValidationException("Günlük ücret sıfırdan büyük olmalıdır!");

    var startUtc = startDate.ToUniversalTime();
    var endUtc = endDate.ToUniversalTime();

    if (startUtc >= endUtc)
      throw new DomainValidationException("Başlangıç tarihi bitiş tarihinden önce olmalıdır!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();

    RentalNumber = rentalNumber.Trim();
    CustomerId = customerId;
    Customer = null!;
    VehicleId = vehicleId;
    Vehicle = null!;
    PickupBranchId = pickupBranchId;
    PickupBranch = null!;
    ReturnBranchId = returnBranchId;
    StartDate = startUtc;
    EndDate = endUtc;
    DailyPrice = dailyPrice;
    Notes = notes;

    TotalDays = CalculateRentalDays(startUtc, endUtc);
    TotalPrice = DailyPrice * TotalDays;

    // Rental Pending başlar; teslimat ile Active olur.
    Status = RentalStatus.Pending;
    ActualPickupAt = null;

    FullPaymentPaid = isFullPaymentPaid;
    FullPaymentPaidAt = isFullPaymentPaid ? nowUtc : null;
  }

  public string RentalNumber { get; private set; }
  public Guid CustomerId { get; private set; }
  public Customer Customer { get; private set; }
  public Guid VehicleId { get; private set; }
  public Vehicle Vehicle { get; private set; }
  public Guid PickupBranchId { get; private set; }
  public Branch PickupBranch { get; private set; }
  public Guid? ReturnBranchId { get; private set; }
  public Branch? ReturnBranch { get; private set; }
  public DateTimeOffset StartDate { get; private set; }
  public DateTimeOffset EndDate { get; private set; }
  public int TotalDays { get; private set; }
  public DateTimeOffset? ActualPickupAt { get; private set; }
  public DateTimeOffset? ActualReturnAt { get; private set; }
  public int? ReturnKilometer { get; private set; }
  public decimal DailyPrice { get; private set; }
  public decimal TotalPrice { get; private set; }
  public decimal? BillablePrice { get; private set; }

  public bool FullPaymentPaid { get; private set; }
  public DateTimeOffset? FullPaymentPaidAt { get; private set; }
  public string? PaymentId { get; private set; }

  public RentalStatus Status { get; private set; }
  public string? CancellationReason { get; private set; }
  public DateTimeOffset? CompletedAt { get; private set; }
  public DateTimeOffset? CancelledAt { get; private set; }

  public Guid? ProtectionPackageId { get; private set; }
  public ProtectionPackage? ProtectionPackage { get; private set; }
  public decimal? ProtectionDailyPrice { get; private set; }
  public decimal? ProtectionDeductibleAmount { get; private set; }
  public decimal ProtectionTotalPrice { get; private set; }

  public IReadOnlyCollection<RentalExtra> Extras => _extras.AsReadOnly();
  public string? Notes { get; private set; }
  public string? AdminNotes { get; private set; }

  public IReadOnlyCollection<VehicleInspection> Inspections => _inspections.AsReadOnly();

  public VehicleInspection? PickupInspection => _inspections.FirstOrDefault(i => i.Type == InspectionType.Pickup);
  public VehicleInspection? ReturnInspection => _inspections.FirstOrDefault(i => i.Type == InspectionType.Return);

  // ==================== DOMAIN METOTLARI ====================

  public void Activate(Guid updatedBy, DateTimeOffset? actualPickupAt = null, DateTimeOffset? utcNow = null)
  {
    if (Status != RentalStatus.Pending)
      throw new DomainValidationException("Sadece 'Pending' durumdaki kiralamalar aktifleştirilebilir!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    var pickupUtc = (actualPickupAt ?? nowUtc).ToUniversalTime();

    if (pickupUtc > nowUtc.AddMinutes(5))
      throw new DomainValidationException("Teslim alma zamanı gelecekte olamaz!");

    Status = RentalStatus.Active;
    ActualPickupAt = pickupUtc;
    UpdateMetadata(updatedBy);
  }

  public void SetProtectionPackage(ProtectionPackage package, ProtectionPricing pricing)
  {
    ArgumentNullException.ThrowIfNull(package);
    ArgumentNullException.ThrowIfNull(pricing);

    if (ProtectionPackageId.HasValue)
      throw new DomainValidationException("Bu kiralamaya zaten koruma paketi eklenmiş!");

    if (!package.IsActive || package.IsDeleted)
      throw new DomainValidationException("Koruma paketi aktif değil!");

    ProtectionPackageId = package.Id;
    ProtectionPackage = package;
    ProtectionDailyPrice = pricing.DailyPrice;
    ProtectionDeductibleAmount = pricing.DeductibleAmount;
    ProtectionTotalPrice = (pricing.DailyPrice ?? 0m) * TotalDays;

    RecalculateTotalPrice();
  }

  public void SetVehicle(Vehicle vehicle)
  {
    ArgumentNullException.ThrowIfNull(vehicle);
    if (vehicle.Id != VehicleId)
      throw new DomainValidationException("Araç ID uyuşmuyor!");
    Vehicle = vehicle;
  }

  public void SetCustomer(Customer customer)
  {
    ArgumentNullException.ThrowIfNull(customer);
    if (customer.Id != CustomerId)
      throw new DomainValidationException("Müşteri ID uyuşmuyor!");
    Customer = customer;
  }

  public void SetPickupBranch(Branch pickupBranch)
  {
    ArgumentNullException.ThrowIfNull(pickupBranch);
    if (pickupBranch.Id != PickupBranchId)
      throw new DomainValidationException("Alış şubesi ID uyuşmuyor!");
    PickupBranch = pickupBranch;
  }

  public void SetReturnBranch(Branch? returnBranch)
  {
    if (ReturnBranchId.HasValue && returnBranch is null)
      throw new DomainValidationException("İade şubesi ID'si var ama branch null!");

    if (ReturnBranchId is { } retId && returnBranch!.Id != retId)
      throw new DomainValidationException("İade şubesi ID uyuşmuyor!");

    ReturnBranch = returnBranch;
  }

  public void SetPaymentId(string paymentId)
  {
    if (string.IsNullOrWhiteSpace(paymentId))
      throw new DomainValidationException("Ödeme ID boş olamaz!");
    PaymentId = paymentId.Trim();
  }

  public void MarkPaymentCompleted(string paymentId, Guid updatedBy, DateTimeOffset? paidAt = null, DateTimeOffset? utcNow = null)
  {
    SetPaymentId(paymentId);
    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    FullPaymentPaid = true;
    FullPaymentPaidAt = (paidAt ?? nowUtc).ToUniversalTime();
    UpdateMetadata(updatedBy);
  }

  public void MarkAsCompleted(
      DateTimeOffset actualReturnAt,
      int returnKilometer,
      Guid updatedBy,
      decimal? lateFee = null,
      DateTimeOffset? utcNow = null)
  {
    if (Status is not (RentalStatus.Active or RentalStatus.Overdue))
      throw new DomainValidationException("Sadece 'Active' veya 'Overdue' durumdaki kiralamalar tamamlanabilir!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    var actualReturnAtUtc = actualReturnAt.ToUniversalTime();

    if (actualReturnAtUtc > nowUtc.AddMinutes(5))
      throw new DomainValidationException("İade zamanı gelecekte olamaz!");

    var pickupTimeUtc = (ActualPickupAt ?? StartDate).ToUniversalTime();
    if (actualReturnAtUtc < pickupTimeUtc)
      throw new DomainValidationException("İade zamanı teslim alma zamanından önce olamaz!");

    var dayDifference = nowUtc.UtcDateTime.Date.Subtract(actualReturnAtUtc.UtcDateTime.Date).Days;
    if (dayDifference > 7)
    {
      throw new DomainValidationException(
          $"İade zamanı çok eski! En fazla 7 gün öncesi olabilir. Girilen: {actualReturnAtUtc:dd.MM.yyyy HH:mm}");
    }

    if (returnKilometer < 0)
      throw new DomainValidationException("İade kilometresi negatif olamaz!");

    if (PickupInspection is not null && returnKilometer < PickupInspection.Kilometer)
    {
      throw new DomainValidationException(
          $"İade kilometresi ({returnKilometer:N0}) teslim kilometresinden ({PickupInspection.Kilometer:N0}) küçük olamaz!");
    }

    if (lateFee is < 0)
      throw new DomainValidationException("Gecikme cezası negatif olamaz!");

    // Tutarlı faturalandırma: erken iade olsa bile planlanan bitişe kadar,
    // geç iade olursa fiili iade zamanına kadar gün hesabı yapılır.
    var plannedEndUtc = EndDate.ToUniversalTime();
    var billableEndUtc = actualReturnAtUtc < plannedEndUtc ? plannedEndUtc : actualReturnAtUtc;

    var billableDays = CalculateRentalDays(pickupTimeUtc, billableEndUtc);
    var extrasTotal = _extras.Sum(e => e.TotalPrice);
    var appliedLateFee = lateFee ?? 0m;

    Status = RentalStatus.Completed;
    ActualReturnAt = actualReturnAtUtc;
    ReturnKilometer = returnKilometer;
    CompletedAt = nowUtc;
    BillablePrice = (DailyPrice * billableDays) + extrasTotal + ProtectionTotalPrice + appliedLateFee;

    UpdateMetadata(updatedBy);
  }

  /// Süresi geçmiş aktif kiralamayı "Gecikmiş" (Overdue) durumuna alır.
  public void MarkAsOverdue(Guid updatedBy)
  {
    if (Status != RentalStatus.Active)
      throw new DomainValidationException("Sadece 'Active' durumdaki kiralamalar gecikmiş olarak işaretlenebilir!");

    Status = RentalStatus.Overdue;
    UpdateMetadata(updatedBy);
  }

  public void Cancel(string reason, Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (Status == RentalStatus.Completed)
      throw new DomainValidationException("Tamamlanmış kiralama iptal edilemez!");

    if (Status == RentalStatus.Cancelled)
      throw new DomainValidationException("Kiralama zaten iptal edilmiş!");

    if (Status == RentalStatus.Overdue)
      throw new DomainValidationException("Gecikmiş kiralamalar iptal edilemez, önce iade alınmalıdır!");

    if (Status is not (RentalStatus.Pending or RentalStatus.Active))
      throw new DomainValidationException("Sadece bekleyen veya aktif kiralamalar iptal edilebilir!");

    if (string.IsNullOrWhiteSpace(reason))
      throw new DomainValidationException("İptal sebebi zorunludur!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();

    Status = RentalStatus.Cancelled;
    CancellationReason = reason.Trim();
    CancelledAt = nowUtc;

    UpdateMetadata(updatedBy);
  }

  public void AddExtra(RentalExtra extra, Guid updatedBy)
  {
    ArgumentNullException.ThrowIfNull(extra);

    if (extra.RentalId != Guid.Empty && extra.RentalId != Id)
      throw new DomainValidationException("Ekstra kaydı bu kiralamaya ait değil!");

    if (Status is not (RentalStatus.Pending or RentalStatus.Active or RentalStatus.Overdue))
      throw new DomainValidationException("Sadece bekleyen, aktif veya gecikmiş kiralamalara ekstra eklenebilir!");

    if (_extras.Any(e => e.ExtraId == extra.ExtraId))
      throw new DomainValidationException("Bu ekstra zaten eklenmiş!");

    _extras.Add(extra);
    RecalculateTotalPrice();
    UpdateMetadata(updatedBy);
  }

  public void RemoveExtra(Guid extraId, Guid updatedBy)
  {
    var extra = _extras.FirstOrDefault(e => e.ExtraId == extraId);
    if (extra == null)
      throw new DomainValidationException("Bu ekstra kiralamada bulunamadı!");

    if (Status is not (RentalStatus.Pending or RentalStatus.Active or RentalStatus.Overdue))
      throw new DomainValidationException("Sadece bekleyen, aktif veya gecikmiş kiralamalardan ekstra çıkarılabilir!");

    _extras.Remove(extra);
    RecalculateTotalPrice();
    UpdateMetadata(updatedBy);
  }

  public void AddInspection(VehicleInspection inspection)
  {
    ArgumentNullException.ThrowIfNull(inspection);

    if (inspection.RentalId != Id)
      throw new DomainValidationException("Ekspertiz kiralama ID'si uyuşmuyor!");

    if (_inspections.Any(i => i.Type == inspection.Type))
      throw new DomainValidationException($"Bu kiralama için zaten bir {inspection.Type} ekspertizi var!");

    _inspections.Add(inspection);
  }

  public void SetAdminNotes(string? adminNotes, Guid updatedBy)
  {
    AdminNotes = adminNotes;
    UpdateMetadata(updatedBy);
  }

  private void RecalculateTotalPrice()
  {
    TotalPrice = (DailyPrice * TotalDays) + _extras.Sum(e => e.TotalPrice) + ProtectionTotalPrice;
  }

  private static int CalculateRentalDays(DateTimeOffset start, DateTimeOffset end)
  {
    var duration = end - start;
    return Math.Max(1, (int)Math.Ceiling(duration.TotalDays));
  }
}