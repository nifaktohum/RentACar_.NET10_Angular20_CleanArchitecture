namespace Domain.Entities.Rentals;

public enum RentalStatus
{
  Pending = 0,     // ✅ YENİ: Kiralama oluşturuldu, araç henüz teslim edilmedi
  Active = 1,      // Araç teslim edildi, kirada
  Completed = 2,   // Araç iade alındı
  Cancelled = 3,    // İptal edildi
  Overdue = 4
}