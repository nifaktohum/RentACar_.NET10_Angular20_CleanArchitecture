namespace Application.Features.Rentals.Dto;

public sealed record InspectionDto(
    int Kilometer,
    int FuelLevel,
    string? Notes,
    string? CustomerSignatureBase64,
    string? VideoUrl,
    List<DamageDto>? Damages,
    List<InspectionPhotoDto>? Photos);



public sealed record DamageDto(
    string Location,
    string Severity,
    string? Description,
    string? PhotoUrl,
    bool IsPreExisting,
    decimal? EstimatedCost);


public sealed record InspectionPhotoDto(
    string Category,
    string PhotoUrl,
    string? Caption = null,
    int SortOrder = 0);