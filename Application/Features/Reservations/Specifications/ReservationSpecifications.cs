using Application.Common.Extensions;
using Application.Common.Helpers.Filters;
using Application.Common.Helpers.Sorting;
using Application.Specifications;
using Domain.Entities.Reservations;
using Domain.Entities.Reservations.Enum;
using Domain.Specifications;

namespace Application.Features.Reservations.Specifications;


// ==================== DETAY ====================

public sealed class ReservationByIdWithDetailsSpecification : BaseSpecification<Reservation>
{
  public ReservationByIdWithDetailsSpecification(Guid id)
      : base(r => r.Id == id && !r.IsDeleted)
  {
    AddInclude(r => r.Customer);
    AddInclude(r => r.Vehicle);
    AddInclude(r => r.Vehicle.VehicleModel);
    AddInclude(r => r.PickupBranch);
    AddInclude(r => r.ReturnBranch!);
    AddInclude(r => r.ProtectionPackage!);
    AddInclude(r => r.Extras);
    AddInclude("Extras.Extra");

    // ✅ EKSPERTİZ EKLEMELERİ
    AddInclude(r => r.Inspections);
    AddInclude("Inspections.Damages");
    AddInclude("Inspections.Photos");
  }
}

public sealed class ReservationByIdSpecification : BaseSpecification<Reservation>
{
  public ReservationByIdSpecification(Guid id)
      : base(r => r.Id == id && !r.IsDeleted)
  {
  }
}

// ==================== LİSTE ====================

public sealed class GetAllReservationsSpecification : BaseSpecification<Reservation>
{
  public GetAllReservationsSpecification(ReservationSpecParams? specParams, bool includeAll = false)
      : base(ReservationFilterExtensions.BuildFilter(specParams, includeAll))
  {
    AddInclude(r => r.Customer);
    AddInclude(r => r.Vehicle);
    AddInclude(r => r.Vehicle.VehicleModel);
    AddInclude(r => r.PickupBranch);
    AddInclude(r => r.ProtectionPackage!);
    // ✅ İSTEĞE BAĞLI: Liste için
    AddInclude(r => r.Inspections);
    AddInclude("Inspections.Damages");
    AddInclude("Inspections.Photos");

    this.ApplyReservationSorting(specParams?.Sort);
    this.ApplyPaging(specParams ?? new ReservationSpecParams());
  }
}


// Müşterinin rezervasyonları
public sealed class ReservationsByCustomerSpecification : BaseSpecification<Reservation>
{
  public ReservationsByCustomerSpecification(Guid customerId, ReservationSpecParams? specParams = null)
      : base(r => r.CustomerId == customerId && !r.IsDeleted)
  {
    AddInclude(r => r.Vehicle);
    AddInclude(r => r.Vehicle.VehicleModel);
    AddInclude(r => r.PickupBranch);
    AddInclude(r => r.ProtectionPackage!);

    this.ApplyReservationSorting(specParams?.Sort ?? "latest");
    this.ApplyPaging(specParams ?? new ReservationSpecParams());
  }
}

// ==================== MÜSAİTLİK ====================

public sealed class ConflictingReservationsSpecification : BaseSpecification<Reservation>
{
  public ConflictingReservationsSpecification(
      Guid vehicleId,
      DateTimeOffset startDate,
      DateTimeOffset endDate)
      : base(r => r.VehicleId == vehicleId
          && !r.IsDeleted
          && (
                (r.Status == ReservationStatus.Confirmed && r.FullPaymentPaid)
             || r.Status == ReservationStatus.Active
             || (r.Status == ReservationStatus.Confirmed
                 && !r.FullPaymentPaid
                 && r.DepositLockDeadline != null
                 && r.DepositLockDeadline > DateTimeOffset.UtcNow)
             || (r.Status == ReservationStatus.PendingPayment
                 && r.PaymentDeadline > DateTimeOffset.UtcNow)
             )
          && r.PlannedStartDate < endDate
          && startDate < r.PlannedEndDate)
  {
  }
}

// ==================== JOB ====================

// 15 Dakikalık Ödeme Süresi Dolanlar (PendingPayment)
public sealed class ExpiredPendingPaymentsSpecification : BaseSpecification<Reservation>
{
  public ExpiredPendingPaymentsSpecification()
      : base(r => r.Status == ReservationStatus.PendingPayment
          && r.PaymentDeadline < DateTimeOffset.UtcNow
          && !r.IsDeleted)
  {
    AddInclude(r => r.Vehicle);
  }
}

// 24 Saatlik Depozito Sonrası Tam Ödeme Süresi Dolanlar (Confirmed)
public sealed class ExpiredDepositLocksSpecification : BaseSpecification<Reservation>
{
  public ExpiredDepositLocksSpecification()
      : base(r => r.Status == ReservationStatus.Confirmed
          && !r.FullPaymentPaid
          && r.DepositLockDeadline.HasValue
          && r.DepositLockDeadline.Value < DateTimeOffset.UtcNow
          && !r.IsDeleted)
  {
    AddInclude(r => r.Vehicle);
  }
}
