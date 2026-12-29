namespace Application.Features.Inspections.Dto;

public sealed record InspectionExtraDto(
    Guid ExtraId,
    int Quantity
);