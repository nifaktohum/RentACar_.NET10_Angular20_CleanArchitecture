namespace Domain.Entities.Reservations.Enum;

/// Rezervasyonun yaşam döngüsündeki durumunu belirtir.
public enum ReservationStatus
{
  // ==================== AKTİF SÜREÇ ====================

  PendingPayment = 1,   /// Kapora bekleniyor (15 dakika)
  Confirmed = 2,        /// Kapora alındı, araç kilitli, teslim bekleniyor (24 saat)
  Active = 3,           /// Araç teslim edildi, kiralama başladı, blokla (tarih aralığı)
  Completed = 4,        /// Araç iade edildi

  // ==================== KÖTÜ SONUÇLAR ====================

  Expired = 5,          /// 24 saat içinde kapora gelmedi
  NoShow = 6,           /// 24 saat içinde teslim alınmadı (kapora yandı)
  Cancelled = 7         /// Müşteri iptal etti
}

// public enum RentalStatus
// {
//   Pending = 0,     // ✅ YENİ: Kiralama oluşturuldu, araç henüz teslim edilmedi
//   Active = 1,      // Araç teslim edildi, kirada
//   Completed = 2,   // Araç iade alındı
//   Cancelled = 3    // İptal edildi
// }