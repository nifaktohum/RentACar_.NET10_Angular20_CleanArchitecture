namespace Application.Features.Rentals.Dto;

// public sealed record RentalStatsDto(
//     int TotalCount,               // Toplam kiralama kaydı sayısı
//     int PendingPaymentCount,      // Ödeme bekleyen kiralama sayısı
//     int ConfirmedCount,           // Onaylanmış kiralama sayısı
//     int DepositOnlyCount,         // Yalnızca kapora/depozito ödemesi alınmış kiralama sayısı
//     int FullPaidCount,            // Tam ödemesi alınmış kiralama sayısı
//     int ActiveCount,              // Şu an aktif (araç teslim edilmiş ve kirada) kiralama sayısı
//     int OverdueCount,             // İade süresi geçmiş (gecikmiş) kiralama sayısı
//     int CompletedCount,           // Sorunsuz veya iadesiyle birlikte tamamlanmış kiralama sayısı
//     int ExpiredCount,             // Süresi dolduğu için otomatik kapanan/geçersizleşen kiralama sayısı
//     int NoShowCount,              // Müşterinin teslimata gelmediği (no-show) kiralama sayısı
//     int CancelledCount            // İptal edilmiş kiralama sayısı
// );

public sealed record RentalStatsDto(
    int TotalCount,
    int PendingCount,
    int ActiveCount,
    int OverdueCount,
    int CompletedCount,
    int CancelledCount
);