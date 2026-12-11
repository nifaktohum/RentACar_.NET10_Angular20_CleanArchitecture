namespace Domain.Entities.Rentals;

public enum RentalStatus
{
  Active = 1,      // Araç teslim edildi, kirada
  Completed = 2,   // Araç iade alındı
  Cancelled = 3    // İptal edildi
}