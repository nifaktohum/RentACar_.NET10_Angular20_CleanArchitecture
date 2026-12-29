namespace Application.Features.Rentals.Dto;

public sealed record RentalListDto(
    Guid Id,
    string RentalNumber,
    string CustomerFullName,
    string VehicleInfo,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    int TotalDays,
    string Status,
    decimal TotalPrice,
decimal BillablePrice,
    bool FullPaymentPaid,
    Guid? ProtectionPackageId,
    string? ProtectionPackageName,
    decimal ProtectionTotalPrice,
    bool HasPickupInspection,
    bool HasReturnInspection,
    DateTimeOffset CreatedAt
);