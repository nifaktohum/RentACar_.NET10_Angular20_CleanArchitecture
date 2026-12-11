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
    bool FullPaymentPaid,
    Guid? ProtectionPackageId,
    string? ProtectionPackageName,
    decimal ProtectionTotalPrice,
    DateTimeOffset CreatedAt
);