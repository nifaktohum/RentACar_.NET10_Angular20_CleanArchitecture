namespace Application.Features.Dashboard.Dto;

/// Yaklaşan teslimler (Active rezervasyonlar)
public sealed record UpcomingReturnDto
{
  public Guid ReservationId { get; init; }
  public string ReservationNumber { get; init; } = string.Empty;
  public string CustomerName { get; init; } = string.Empty;
  public string VehiclePlate { get; init; } = string.Empty;
  public DateTimeOffset PlannedEndDate { get; init; }
  public int DaysRemaining { get; init; }    // Bugünden itibaren kalan gün
}