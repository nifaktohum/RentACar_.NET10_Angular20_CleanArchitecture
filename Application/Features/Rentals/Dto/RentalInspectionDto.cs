namespace Application.Features.Rentals.Dto;

public sealed record RentalInspectionDto(
    Guid Id,
    string Type,
    int Kilometer,
    int FuelLevel,
    string? Notes,
    string? CustomerSignatureBase64,
    string? VideoUrl,
    List<RentalDamageDto> Damages,
    List<RentalPhotoDto> Photos);

public sealed record RentalDamageDto(
    string Location,
    string Severity,
    string? Description,
    string? PhotoUrl,
    bool IsPreExisting,
    decimal? EstimatedCost);

public sealed record RentalPhotoDto(
    Guid Id,
    string Category,
    string PhotoUrl,
    string? Caption,
    int SortOrder);