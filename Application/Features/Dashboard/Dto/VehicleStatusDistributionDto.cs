namespace Application.Features.Dashboard.Dto;

/// Araç durum dağılımı (grafik için)
public sealed record VehicleStatusDistributionDto
{
  public string Status { get; init; } = string.Empty;   // "Available", "Rented", "Maintenance", "OutOfService"
  public int Count { get; init; }
  public decimal Percentage { get; init; }
}