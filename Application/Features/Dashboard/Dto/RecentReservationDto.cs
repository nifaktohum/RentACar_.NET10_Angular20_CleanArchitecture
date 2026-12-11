namespace Application.Features.Dashboard.Dto;

/// Son rezervasyonlar listesi için özet DTO
public sealed record RecentReservationDto
{
  public Guid Id { get; init; }
  public string ReservationNumber { get; init; } = string.Empty;
  public string CustomerName { get; init; } = string.Empty;   // Bireysel: Ad Soyad, Kurumsal: Şirket Adı
  public string CustomerType { get; init; } = string.Empty;   // "Individual" / "Corporate"
  public string VehiclePlate { get; init; } = string.Empty;
  public string VehicleBrandModel { get; init; } = string.Empty;
  public DateTimeOffset PlannedStartDate { get; init; }
  public DateTimeOffset PlannedEndDate { get; init; }
  public decimal TotalPrice { get; init; }
  public string Status { get; init; } = string.Empty;         // "PendingPayment", "Confirmed", "Active"...
  public DateTimeOffset CreatedAt { get; init; }
}