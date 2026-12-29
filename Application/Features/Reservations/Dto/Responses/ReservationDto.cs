namespace Application.Features.Reservations.Dto.Responses;

// listelenen rezervasyonların hafif, performanslı ve öz versiyonudur.
public sealed record ReservationDto(
    Guid Id,
    string ReservationNumber,
    string CustomerFullName,
    string VehicleInfo,
    DateTimeOffset PlannedStartDate,
    DateTimeOffset PlannedEndDate,
    int PlannedDays,
    string Status,
    decimal TotalPrice,
    decimal BillablePrice, 
    decimal DepositAmount,
    bool DepositPaid,
    bool FullPaymentPaid,
    Guid? ProtectionPackageId,
    string? ProtectionPackageName,
    decimal ProtectionTotalPrice,
    bool HasPickupInspection,
    bool HasReturnInspection,
    DateTimeOffset CreatedAt
);