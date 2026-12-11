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
      bool isFullPaymentPaid = true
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

    if (returnBranchId.HasValue && returnBranchId.Value == Guid.Empty)
      throw new DomainValidationException("İade şubesi geçersizdir!");

    if (dailyPrice <= 0)
      throw new DomainValidationException("Günlük ücret sıfırdan büyük olmalıdır!");

    if (startDate >= endDate)
      throw new DomainValidationException("Başlangıç tarihi bitiş tarihinden önce olmalıdır!");

    var now = DateTimeOffset.UtcNow;

    RentalNumber = rentalNumber.Trim();
    CustomerId = customerId;
    Customer = null!;
    VehicleId = vehicleId;
    Vehicle = null!;
    PickupBranchId = pickupBranchId;
    PickupBranch = null!;
    ReturnBranchId = returnBranchId;
    StartDate = startDate;
    EndDate = endDate;
    DailyPrice = dailyPrice;
    Notes = notes;


    TotalDays = CalculateRentalDays(startDate, endDate);
    TotalPrice = DailyPrice * TotalDays;

    Status = RentalStatus.Active;
    ActualPickupAt = now;

    FullPaymentPaid = isFullPaymentPaid;
    FullPaymentPaidAt = isFullPaymentPaid ? now : null;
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

  // ---------- Ödeme: Tam Ödeme (Katman 3) ----------
  public bool FullPaymentPaid { get; private set; }
  public DateTimeOffset? FullPaymentPaidAt { get; private set; }
  public string? PaymentId { get; private set; }

  // ---------- Durum ve Süreler ----------
  public RentalStatus Status { get; private set; }
  public string? CancellationReason { get; private set; }
  public DateTimeOffset? CompletedAt { get; private set; }
  public DateTimeOffset? CancelledAt { get; private set; }

  // ---------- Koruma Paketi ----------
  public Guid? ProtectionPackageId { get; private set; }
  public ProtectionPackage? ProtectionPackage { get; private set; }
  // Fiyat snapshot (paket sonradan değişse bile rezervasyon etkilenmez)
  public decimal? ProtectionDailyPrice { get; private set; }
  public decimal? ProtectionDeductibleAmount { get; private set; }
  public decimal ProtectionTotalPrice { get; private set; }

  // ---------- Extras ----------
  public IReadOnlyCollection<RentalExtra> Extras => _extras.AsReadOnly();
  public string? Notes { get; private set; }
  public string? AdminNotes { get; private set; }

  private readonly List<VehicleInspection> _inspections = new();
  public IReadOnlyCollection<VehicleInspection> Inspections => _inspections.AsReadOnly();

  public VehicleInspection? PickupInspection => _inspections.FirstOrDefault(i => i.Type == InspectionType.Pickup);
  public VehicleInspection? ReturnInspection => _inspections.FirstOrDefault(i => i.Type == InspectionType.Return);


  // ==================== DOMAIN METOTLARI ====================

  public void SetProtectionPackage(ProtectionPackage package, ProtectionPricing pricing)
  {
    if (package == null) throw new ArgumentNullException(nameof(package));
    if (pricing == null) throw new ArgumentNullException(nameof(pricing));

    if (ProtectionPackageId.HasValue)
      throw new DomainValidationException("Bu kiralamaya zaten koruma paketi eklenmiş!");

    if (!package.IsActive || package.IsDeleted)
      throw new DomainValidationException("Koruma paketi aktif değil!");

    ProtectionPackageId = package.Id;
    ProtectionPackage = package;
    ProtectionDailyPrice = pricing.DailyPrice;
    ProtectionDeductibleAmount = pricing.DeductibleAmount;
    ProtectionTotalPrice = (pricing.DailyPrice ?? 0m) * TotalDays;

    RecalculateTotalPrice(); // ✅ Fiyatı güncelle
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

    if (ReturnBranchId.HasValue && returnBranch!.Id != ReturnBranchId.Value)
      throw new DomainValidationException("İade şubesi ID uyuşmuyor!");

    ReturnBranch = returnBranch;
  }

  public void SetPaymentId(string paymentId)
  {
    if (string.IsNullOrWhiteSpace(paymentId))
      throw new DomainValidationException("Ödeme ID boş olamaz!");

    PaymentId = paymentId.Trim();
  }

  public void MarkPaymentCompleted(string paymentId, Guid updatedBy, DateTimeOffset? paidAt = null)
  {
    SetPaymentId(paymentId);
    FullPaymentPaid = true;
    FullPaymentPaidAt = paidAt ?? DateTimeOffset.UtcNow;
    UpdateMetadata(updatedBy);
  }

  public void MarkAsCompleted(DateTimeOffset actualReturnAt, int returnKilometer, Guid updatedBy)
  {
    if (Status != RentalStatus.Active)
      throw new DomainValidationException("Sadece 'Active' durumdaki kiralamalar tamamlanabilir!");

    // ⭐ actualReturnAt'i UTC'ye çevir (frontend'den ne gelirse gelsin)
    var actualReturnAtUtc = actualReturnAt.ToUniversalTime();
    var nowUtc = DateTimeOffset.UtcNow;

    // Gelecek tarih kontrolü (UTC'de)
    if (actualReturnAtUtc > nowUtc)
      throw new DomainValidationException("İade zamanı gelecekte olamaz!");

    // Teslim alma tarihinden önce olamaz (UTC'de)
    if (ActualPickupAt.HasValue && actualReturnAtUtc < ActualPickupAt.Value.ToUniversalTime())
      throw new DomainValidationException("İade zamanı teslim alma zamanından önce olamaz!");

    // Çok eski tarih kontrolü (UTC'de)
    var todayUtc = DateOnly.FromDateTime(nowUtc.UtcDateTime);
    var returnDateUtc = DateOnly.FromDateTime(actualReturnAtUtc.UtcDateTime);
    var dayDifference = todayUtc.DayNumber - returnDateUtc.DayNumber;
    if (dayDifference > 7)
      throw new DomainValidationException($"İade zamanı çok eski! En fazla 7 gün öncesi olabilir. Girilen: {actualReturnAtUtc:dd.MM.yyyy HH:mm}");

    if (returnKilometer < 0)
      throw new DomainValidationException("İade kilometresi negatif olamaz!");

    var now = DateTimeOffset.UtcNow;
    var pickupTime = ActualPickupAt ?? StartDate;
    var billableDays = CalculateRentalDays(pickupTime, actualReturnAtUtc);
    var extrasTotal = _extras.Sum(e => e.TotalPrice);

    Status = RentalStatus.Completed;
    ActualReturnAt = actualReturnAtUtc;  // ⭐ UTC olarak sakla
    ReturnKilometer = returnKilometer;
    CompletedAt = now;
    BillablePrice = (DailyPrice * billableDays) + extrasTotal + ProtectionTotalPrice;

    UpdateMetadata(updatedBy);
  }

  public void Cancel(string reason, Guid updatedBy)
  {
    if (Status == RentalStatus.Completed)
      throw new DomainValidationException("Tamamlanmış kiralama iptal edilemez!");

    if (Status == RentalStatus.Cancelled)
      throw new DomainValidationException("Kiralama zaten iptal edilmiş!");

    if (string.IsNullOrWhiteSpace(reason))
      throw new DomainValidationException("İptal sebebi zorunludur!");

    Status = RentalStatus.Cancelled;
    CancellationReason = reason.Trim();
    CancelledAt = DateTimeOffset.UtcNow;

    UpdateMetadata(updatedBy);
  }

  public void AddExtra(RentalExtra extra, Guid updatedBy)
  {
    ArgumentNullException.ThrowIfNull(extra);

    if (extra.RentalId != Guid.Empty && extra.RentalId != Id)
      throw new DomainValidationException("Ekstra kaydı bu kiralamaya ait değil!");

    if (Status != RentalStatus.Active)
      throw new DomainValidationException("Sadece aktif kiralamalara ekstra eklenebilir!");

    if (extra.RentalId != Guid.Empty && extra.RentalId != Id)
      throw new DomainValidationException("Ekstra kaydı bu kiralamaya ait değil!");

    if (_extras.Any(e => e.ExtraId == extra.ExtraId))
      throw new DomainValidationException("Bu ekstra zaten eklenmiş!");

    _extras.Add(extra);
    RecalculateTotalPrice();
    UpdateMetadata(updatedBy);
  }

  public void AddInspection(VehicleInspection inspection)
  {
    if (inspection == null) throw new ArgumentNullException(nameof(inspection));
    if (inspection.RentalId != Id)
      throw new DomainValidationException("Ekspertiz kiralama ID'si uyuşmuyor!");

    if (_inspections.Any(i => i.Type == inspection.Type))
      throw new DomainValidationException($"Bu kiralama için zaten bir {inspection.Type} ekspertizi var!");

    _inspections.Add(inspection);
  }

  private void RecalculateTotalPrice()
  {
    var extrasTotal = _extras.Sum(e => e.TotalPrice);
    // ✅ ProtectionTotalPrice'ı da toplama ekledik
    TotalPrice = (DailyPrice * TotalDays) + extrasTotal + ProtectionTotalPrice;
  }

  private static int CalculateRentalDays(DateTimeOffset start, DateTimeOffset end)
  {
    var duration = end - start;
    return Math.Max(1, (int)Math.Ceiling(duration.TotalDays));
  }
}