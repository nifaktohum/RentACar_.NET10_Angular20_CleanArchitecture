namespace Application.Features.Dashboard.Dto;

/// Dashboard üst kartlarındaki (KPI) özet veriler
public sealed record DashboardStatsDto
{
  public int TotalVehicles { get; init; }
  public int TotalCustomers { get; init; }
  public int ActiveReservations { get; init; }
  public int PendingReservations { get; init; }
  public decimal TodayRevenue { get; init; }
  public decimal TotalRevenue { get; init; }          // Completed rezervasyonların toplamı
  public decimal PendingRevenue { get; init; }        // Confirmed ama tam ödeme yapılmamış
  public int AvailableVehicles { get; init; }
  public int RentedVehicles { get; init; }
  public int MaintenanceVehicles { get; init; }
  public int OutOfServiceVehicles { get; init; }
}

/*
      public sealed record DashboardStatsDto(
          int TotalVehicles,
          int TotalCustomers,
          int ActiveReservations,
          int PendingReservations,
          decimal TotalRevenue,          // Completed rezervasyonların toplamı
          decimal PendingRevenue,        // Confirmed ama tam ödeme yapılmamış
          int AvailableVehicles,
          int RentedVehicles,
          int MaintenanceVehicles,
          int OutOfServiceVehicles
      );
*/