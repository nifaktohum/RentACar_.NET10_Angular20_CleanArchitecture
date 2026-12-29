using Domain.Abstractions;
using Domain.Entities.Branchs;
using Domain.Entities.Customers;
using Domain.Entities.Extras;
using Domain.Entities.Protection;
using Domain.Entities.Reservations.Enum;
using Domain.Entities.Reservations.Form;
using Domain.Entities.Vehicles;
using Domain.Exceptions;

namespace Domain.Entities.Reservations;

public sealed class Reservation : BaseEntity
{
  // ==================== SABİTLER ====================
  private const int PaymentHoldMinutes = 15;
  private const int DepositLockHours = 24;

  private readonly List<ReservationExtra> _extras = new();
  private readonly List<VehicleInspection> _inspections = new();

  // ==================== PRIVATE CONSTRUCTOR ====================
  private Reservation() : base(Guid.Empty)
  {
    ReservationNumber = string.Empty;
    Customer = null!;
    Vehicle = null!;
    PickupBranch = null!;
  }

  // ==================== PUBLIC CONSTRUCTOR ====================
  public Reservation(
      string reservationNumber,
      Guid customerId,
      Guid vehicleId,
      Guid pickupBranchId,
      Guid? returnBranchId,
      DateTimeOffset plannedStartDate,
      DateTimeOffset plannedEndDate,
      decimal dailyPrice,
      string? notes,
      Guid createdBy,
      DateTimeOffset? utcNow = null
  ) : base(createdBy)
  {
    if (string.IsNullOrWhiteSpace(reservationNumber))
      throw new DomainValidationException("Rezervasyon numarası boş olamaz!", nameof(reservationNumber));

    if (customerId == Guid.Empty)
      throw new DomainValidationException("Müşteri bilgisi zorunludur!", nameof(customerId));

    if (vehicleId == Guid.Empty)
      throw new DomainValidationException("Araç bilgisi zorunludur!", nameof(vehicleId));

    if (pickupBranchId == Guid.Empty)
      throw new DomainValidationException("Alış şubesi zorunludur!", nameof(pickupBranchId));

    if (returnBranchId is { } retId && retId == Guid.Empty)
      throw new DomainValidationException("İade şubesi geçersizdir!", nameof(returnBranchId));

    if (plannedStartDate >= plannedEndDate)
      throw new DomainValidationException("Başlangıç tarihi bitiş tarihinden önce olmalıdır!", nameof(plannedStartDate));

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    if (plannedStartDate.ToUniversalTime() < nowUtc.AddHours(-1))
      throw new DomainValidationException("Başlangıç tarihi geçmişte olamaz!", nameof(plannedStartDate));

    if (dailyPrice <= 0)
      throw new DomainValidationException("Günlük fiyat 0'dan büyük olmalıdır!", nameof(dailyPrice));

    ReservationNumber = reservationNumber.Trim();
    CustomerId = customerId;
    VehicleId = vehicleId;
    PickupBranchId = pickupBranchId;
    ReturnBranchId = returnBranchId;
    PlannedStartDate = plannedStartDate.ToUniversalTime();
    PlannedEndDate = plannedEndDate.ToUniversalTime();
    DailyPrice = dailyPrice;
    Notes = notes;

    PlannedDays = Math.Max(1, (int)Math.Ceiling((PlannedEndDate - PlannedStartDate).TotalDays));

    TotalPrice = DailyPrice * PlannedDays;
    DepositAmount = CalculateDeposit(TotalPrice);
    RemainingAmount = TotalPrice - DepositAmount;

    Status = ReservationStatus.PendingPayment;
    PaymentDeadline = nowUtc.AddMinutes(PaymentHoldMinutes);

    DepositPaid = false;
    FullPaymentPaid = false;

    Customer = null!;
    Vehicle = null!;
    PickupBranch = null!;
  }

  // ==================== PROPERTIES ====================

  public string ReservationNumber { get; private set; }

  public Guid CustomerId { get; private set; }
  public Customer Customer { get; private set; }

  public Guid VehicleId { get; private set; }
  public Vehicle Vehicle { get; private set; }

  public Guid PickupBranchId { get; private set; }
  public Branch PickupBranch { get; private set; }

  public Guid? ReturnBranchId { get; private set; }
  public Branch? ReturnBranch { get; private set; }

  public DateTimeOffset PlannedStartDate { get; private set; }
  public DateTimeOffset PlannedEndDate { get; private set; }
  public int PlannedDays { get; private set; }

  public DateTimeOffset? ActualPickupAt { get; private set; }
  public DateTimeOffset? ActualReturnAt { get; private set; }

  public decimal DailyPrice { get; private set; }
  public decimal TotalPrice { get; private set; }
  public decimal? BillablePrice { get; private set; }
  public decimal DepositAmount { get; private set; }
  public decimal RemainingAmount { get; private set; }

  public decimal ExtrasTotalPrice => _extras.Sum(e => e.TotalPrice);

  public bool DepositPaid { get; private set; }
  public DateTimeOffset? DepositPaidAt { get; private set; }
  public string? PaymentId { get; private set; }
  public DateTimeOffset? DepositLockDeadline { get; private set; }

  public bool FullPaymentPaid { get; private set; }
  public DateTimeOffset? FullPaymentPaidAt { get; private set; }
  public string? FullPaymentId { get; private set; }

  public bool? IsDepositRefunded { get; private set; }
  public decimal? RefundedAmount { get; private set; }
  public decimal? ForfeitedAmount { get; private set; }

  public ReservationStatus Status { get; private set; }
  public DateTimeOffset PaymentDeadline { get; private set; }
  public DateTimeOffset? ConfirmedAt { get; private set; }
  public DateTimeOffset? CompletedAt { get; private set; }
  public DateTimeOffset? CancelledAt { get; private set; }
  public string? CancellationReason { get; private set; }
  public string? Notes { get; private set; }
  public string? AdminNotes { get; private set; }

  public Guid? ProtectionPackageId { get; private set; }
  public ProtectionPackage? ProtectionPackage { get; private set; }
  public decimal? ProtectionDailyPrice { get; private set; }
  public decimal? ProtectionDeductibleAmount { get; private set; }
  public decimal ProtectionTotalPrice { get; private set; }

  public IReadOnlyCollection<ReservationExtra> Extras => _extras.AsReadOnly();
  public IReadOnlyCollection<VehicleInspection> Inspections => _inspections.AsReadOnly();

  public VehicleInspection? PickupInspection => _inspections.FirstOrDefault(i => i.Type == InspectionType.Pickup);
  public VehicleInspection? ReturnInspection => _inspections.FirstOrDefault(i => i.Type == InspectionType.Return);

  // ==================== DOMAIN METOTLARI ====================

  public void SetVehicle(Vehicle vehicle)
  {
    ArgumentNullException.ThrowIfNull(vehicle);
    if (vehicle.Id != VehicleId) throw new DomainValidationException("Araç ID uyuşmuyor!");
    Vehicle = vehicle;
  }

  private static decimal CalculateDeposit(decimal totalPrice)
      => Math.Round(totalPrice * 0.20m, 2);

  public void MarkDepositPaid(string paymentId, Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (Status != ReservationStatus.PendingPayment)
      throw new DomainValidationException($"Rezervasyon ödeme bekleniyor durumunda değil! Mevcut durum: {Status}");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    if (nowUtc > PaymentDeadline)
      throw new DomainValidationException("Ödeme süresi dolmuş! Rezervasyon iptal edilmelidir.");

    if (DepositPaid)
      throw new DomainValidationException("Kapora zaten ödenmiş!");

    if (string.IsNullOrWhiteSpace(paymentId))
      throw new DomainValidationException("Ödeme ID boş olamaz!", nameof(paymentId));

    Status = ReservationStatus.Confirmed;
    DepositPaid = true;
    DepositPaidAt = nowUtc;
    ConfirmedAt = nowUtc;
    PaymentId = paymentId.Trim();
    DepositLockDeadline = nowUtc.AddHours(DepositLockHours);

    UpdateMetadata(updatedBy);
  }

  public void MarkFullPaymentPaid(string fullPaymentId, Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (FullPaymentPaid)
      throw new DomainValidationException("Tam ödeme zaten yapılmış!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();

    if (Status == ReservationStatus.PendingPayment && nowUtc > PaymentDeadline)
      throw new DomainValidationException("Ödeme süresi dolmuş! Rezervasyon iptal edilmelidir.");

    if (Status == ReservationStatus.Confirmed && DepositLockDeadline is { } lockDeadline && nowUtc > lockDeadline)
      throw new DomainValidationException("Depozito sonrası ödeme süresi dolmuş! Rezervasyon iptal edilmelidir.");

    if (Status is not (ReservationStatus.PendingPayment or ReservationStatus.Confirmed))
      throw new DomainValidationException($"Mevcut durumda ({Status}) tam ödeme yapılamaz!");

    if (string.IsNullOrWhiteSpace(fullPaymentId))
      throw new DomainValidationException("Tam ödeme ID boş olamaz!", nameof(fullPaymentId));

    var trimmedId = fullPaymentId.Trim();
    FullPaymentPaid = true;
    FullPaymentPaidAt = nowUtc;
    FullPaymentId = trimmedId;

    if (Status == ReservationStatus.PendingPayment)
    {
      Status = ReservationStatus.Confirmed;
      DepositPaid = true;
      DepositPaidAt = nowUtc;
      ConfirmedAt = nowUtc;
      PaymentId = trimmedId;
    }

    DepositLockDeadline = null;
    UpdateMetadata(updatedBy);
  }

  /// Araç müşteriye teslim edildi → Durum 'Active'.
  public void MarkAsActive(DateTimeOffset actualPickupAt, Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (Status != ReservationStatus.Confirmed)
      throw new DomainValidationException("Sadece 'Onaylı' durumdaki rezervasyon aktifleştirilebilir!");

    if (!FullPaymentPaid)
      throw new DomainValidationException("Tam ödeme yapılmadan araç teslim edilemez!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    var pickupUtc = actualPickupAt.ToUniversalTime();

    if (pickupUtc > nowUtc.AddMinutes(5))
      throw new DomainValidationException("Teslim alma zamanı gelecekte olamaz!");

    if (pickupUtc < PlannedStartDate.AddDays(-1))
    {
      throw new DomainValidationException(
          $"Teslim alma zamanı planlanan başlangıç tarihine çok uzak! Planlanan: {PlannedStartDate:dd.MM.yyyy HH:mm}, Girilen: {pickupUtc:dd.MM.yyyy HH:mm}");
    }

    var dayDifference = nowUtc.UtcDateTime.Date.Subtract(pickupUtc.UtcDateTime.Date).Days;
    if (dayDifference > 7)
    {
      throw new DomainValidationException(
          $"Teslim alma zamanı çok eski! En fazla 7 gün öncesi olabilir. Girilen: {pickupUtc:dd.MM.yyyy HH:mm}");
    }

    Status = ReservationStatus.Active;
    ActualPickupAt = pickupUtc;
    UpdateMetadata(updatedBy);
  }

  public void MarkAsCompleted(DateTimeOffset actualReturnAt, Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (Status != ReservationStatus.Active)
      throw new DomainValidationException("Sadece 'Active' durumdaki rezervasyon tamamlanabilir!");

    if (ActualPickupAt is null)
      throw new DomainValidationException("Teslim alma zamanı set edilmemiş!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    var returnUtc = actualReturnAt.ToUniversalTime();

    if (returnUtc > nowUtc.AddMinutes(5))
      throw new DomainValidationException("İade zamanı gelecekte olamaz!");

    var pickupUtc = ActualPickupAt.Value.ToUniversalTime();
    if (returnUtc < pickupUtc)
      throw new DomainValidationException("İade zamanı teslim alma zamanından önce olamaz!");

    Status = ReservationStatus.Completed;
    ActualReturnAt = returnUtc;
    CompletedAt = nowUtc;

    // Tutarlı faturalandırma: erken iade olsa bile planlanan süre kadar ücret alınır,
    // geç iade olursa fiili iade tarihine kadar gün hesabı yapılır.
    var billableEndUtc = returnUtc < PlannedEndDate ? PlannedEndDate : returnUtc;
    var billableDays = Math.Max(1, (int)Math.Ceiling((billableEndUtc - pickupUtc).TotalDays));

    var vehiclePrice = DailyPrice * billableDays;
    var extrasTotal = _extras.Sum(e => e.TotalPrice);
    BillablePrice = vehiclePrice + extrasTotal + ProtectionTotalPrice;

    UpdateMetadata(updatedBy);
  }

  public void MarkAsExpired(Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (Status != ReservationStatus.PendingPayment)
      throw new DomainValidationException("Sadece 'PendingPayment' durumdaki rezervasyon expire olabilir!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    if (nowUtc < PaymentDeadline)
      throw new DomainValidationException("Ödeme süresi henüz dolmamış!");

    Status = ReservationStatus.Expired;
    UpdateMetadata(updatedBy);
  }

  public void MarkAsCancelledAfterDeposit(Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (Status != ReservationStatus.Confirmed)
      throw new DomainValidationException("Sadece 'Confirmed' durumdaki rezervasyon bu şekilde iptal edilebilir!");

    if (FullPaymentPaid)
      throw new DomainValidationException("Tam ödeme yapılmış rezervasyon bu şekilde iptal edilemez!");

    if (DepositLockDeadline is not { } lockDeadline)
      throw new DomainValidationException("Depozito kilidi set edilmemiş!");

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    if (nowUtc < lockDeadline)
      throw new DomainValidationException("Depozito süresi henüz dolmamış!");

    Status = ReservationStatus.Cancelled;
    CancellationReason = "Depozito süresi doldu — tam ödeme yapılmadı. Depozito iade edilmez.";
    CancelledAt = nowUtc;
    DepositLockDeadline = null;

    UpdateMetadata(updatedBy);
  }

  public void Cancel(string reason, Guid updatedBy, DateTimeOffset? utcNow = null)
  {
    if (Status == ReservationStatus.Cancelled)
      throw new DomainValidationException("Rezervasyon zaten iptal edilmiş!");

    if (Status == ReservationStatus.Completed)
      throw new DomainValidationException("Tamamlanmış rezervasyon iptal edilemez!");

    if (Status == ReservationStatus.Active)
      throw new DomainValidationException("Aktif rezervasyon iptal edilemez! Önce iade alınmalı.");

    if (string.IsNullOrWhiteSpace(reason))
      throw new DomainValidationException("İptal sebebi zorunludur!", nameof(reason));

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    var finalReason = reason.Trim();

    if (DepositPaid && Status == ReservationStatus.Confirmed)
    {
      var refundPercentage = CalculateRefundPercentage(nowUtc);

      RefundedAmount = Math.Round(DepositAmount * refundPercentage, 2);
      ForfeitedAmount = DepositAmount - RefundedAmount;
      IsDepositRefunded = refundPercentage > 0;

      finalReason = refundPercentage switch
      {
        1.0m => $"{finalReason} (Depozito tam iade edildi)",
        0.5m => $"{finalReason} (Kısmi iade: %50, Yanan: {ForfeitedAmount} TL)",
        _ => $"{finalReason} (Depozito yandı - Son 24 saat)"
      };
    }
    else
    {
      IsDepositRefunded = false;
      RefundedAmount = 0;
      ForfeitedAmount = 0;
    }

    Status = ReservationStatus.Cancelled;
    CancellationReason = finalReason;
    CancelledAt = nowUtc;
    DepositLockDeadline = null;

    UpdateMetadata(updatedBy);
  }

  public decimal CalculateRefundPercentage(DateTimeOffset? utcNow = null)
  {
    if (!DepositPaid) return 0m;

    var nowUtc = (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime();
    var hoursUntilStart = (PlannedStartDate - nowUtc).TotalHours;

    if (hoursUntilStart >= 48) return 1.0m;
    if (hoursUntilStart >= 24) return 0.5m;
    return 0.0m;
  }

  public void SetAdminNotes(string? adminNotes, Guid updatedBy)
  {
    AdminNotes = adminNotes;
    UpdateMetadata(updatedBy);
  }

  public void SetProtectionPackage(ProtectionPackage package, ProtectionPricing pricing)
  {
    ArgumentNullException.ThrowIfNull(package);
    ArgumentNullException.ThrowIfNull(pricing);

    if (ProtectionPackageId.HasValue)
      throw new DomainValidationException("Bu rezervasyona zaten koruma paketi eklenmiş!");

    if (!package.IsActive || package.IsDeleted)
      throw new DomainValidationException("Koruma paketi aktif değil!");

    if (pricing.DailyPrice is null && pricing.DeductibleAmount is null)
      throw new DomainValidationException("Koruma paketi için ne günlük fiyat ne muafiyet tanımlı olamaz!");

    ProtectionPackageId = package.Id;
    ProtectionPackage = package;
    ProtectionDailyPrice = pricing.DailyPrice;
    ProtectionDeductibleAmount = pricing.DeductibleAmount;
    ProtectionTotalPrice = (pricing.DailyPrice ?? 0m) * PlannedDays;

    RecalculateTotalPrice();
  }

  public void AddExtra(ReservationExtra extra, Guid updatedBy)
  {
    ArgumentNullException.ThrowIfNull(extra);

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
      throw new DomainValidationException("Bu ekstra rezervasyonda bulunamadı!");

    if (Status is not (ReservationStatus.PendingPayment or ReservationStatus.Confirmed))
      throw new DomainValidationException("Sadece ödeme bekleyen veya onaylı rezervasyonlardan ekstra çıkarılabilir!");

    _extras.Remove(extra);
    RecalculateTotalPrice();
    UpdateMetadata(updatedBy);
  }

  private void RecalculateTotalPrice()
  {
    TotalPrice = (DailyPrice * PlannedDays) + ExtrasTotalPrice + ProtectionTotalPrice;
    DepositAmount = CalculateDeposit(TotalPrice);
    RemainingAmount = TotalPrice - DepositAmount;
  }

  public void AddInspection(VehicleInspection inspection)
  {
    ArgumentNullException.ThrowIfNull(inspection);

    if (inspection.ReservationId != Id)
      throw new DomainValidationException("Ekspertiz rezervasyon ID'si uyuşmuyor!");

    if (_inspections.Any(i => i.Type == inspection.Type))
      throw new DomainValidationException($"Bu rezervasyon için zaten bir {inspection.Type} ekspertizi var!");

    _inspections.Add(inspection);
  }

  public bool IsVehicleLocked(DateTimeOffset? utcNow = null)
      => IsBlocking((utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime());

  public bool CanBeCancelled()
      => Status is ReservationStatus.PendingPayment or ReservationStatus.Confirmed;

  public bool CanBeConfirmed(DateTimeOffset? utcNow = null)
      => Status == ReservationStatus.PendingPayment && (utcNow ?? DateTimeOffset.UtcNow).ToUniversalTime() <= PaymentDeadline;

  public decimal GetPriceDifference()
      => BillablePrice is null ? 0 : BillablePrice.Value - TotalPrice;

  public bool IsBlocking(DateTimeOffset now)
  {
    if (!IsActive || IsDeleted)
      return false;

    var nowUtc = now.ToUniversalTime();

    return Status switch
    {
      ReservationStatus.Active => true,
      ReservationStatus.Confirmed when FullPaymentPaid => true,
      ReservationStatus.Confirmed => DepositLockDeadline is { } deadline && deadline > nowUtc,
      ReservationStatus.PendingPayment => PaymentDeadline > nowUtc,
      _ => false
    };
  }
}