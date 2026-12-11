namespace Application.Features.Reservations.Dto.Responses;

public sealed record ReservationExtraDto(
    Guid ExtraId,               // Ekstra hizmetin sistemdeki benzersiz ID'si
    string Name,                // Ekstra hizmetin adı (Örn: Bebek Koltuğu, GPS, Ek Sürücü)
    decimal UnitPrice,          // Ekstra hizmetin birim fiyatı
    int Quantity,               // Bu ekstradan kaç adet seçildiğinin bilgisi
    int RentalDayCount,         // Kiralamanın toplam gün sayısı (Günlük hesaplamalarda çarpan olarak kritik önem taşır)
    string PriceType,           // Ücretlendirme tipi: Günlük mü ("Daily") yoksa tek seferlik flat ücret mi ("Rental")
    decimal TotalPrice          // Bu ekstra hizmet için hesaplanan toplam tutar (Birim Fiyat x Adet x Gün Sayısı vb.)
);