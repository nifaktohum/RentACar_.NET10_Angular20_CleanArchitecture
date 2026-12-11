using Domain.Abstractions;
using Domain.Entities.Extras.Enum;
using Domain.Exceptions;

namespace Domain.Entities.Extras;

public sealed class ReservationExtra : BaseEntity
{
  // ==================== PRIVATE CONSTRUCTOR (EF Core için) ====================
  private ReservationExtra() : base(Guid.Empty)
  {
    Extra = null!;
  }

  public ReservationExtra(
    Guid reservationId,
    Guid extraId,
    decimal unitPrice,
    int quantity,
    int rentalDayCount,
    PriceType priceType,
    Guid createdBy
) : base(createdBy)
  {
    if (reservationId == Guid.Empty)
      throw new DomainValidationException("Rezervasyon ID boş olamaz!");

    if (extraId == Guid.Empty)
      throw new DomainValidationException("Ekstra ID boş olamaz!");

    if (unitPrice < 0)
      throw new DomainValidationException("Birim fiyat 0'dan küçük olamaz!");

    if (quantity <= 0)
      throw new DomainValidationException("Miktar 0 veya negatif olamaz!");

    if (rentalDayCount <= 0)
      throw new DomainValidationException("Kiralama gün sayısı 0 veya negatif olamaz!");                                                                  

    ReservationId = reservationId;
    ExtraId = extraId;
    UnitPrice = unitPrice;
    Quantity = quantity;
    RentalDayCount = rentalDayCount;
    PriceType = priceType;
    TotalPrice = CalculateTotalPrice();
  }


  public Guid ReservationId { get; private set; }
  public Guid ExtraId { get; private set; }
  public decimal UnitPrice { get; private set; }
  public int Quantity { get; private set; }
  public int RentalDayCount { get; private set; }
  public PriceType PriceType { get; private set; }
  public decimal TotalPrice { get; private set; }

  public Extra Extra { get; private set; } = null!;                                                                                                   

  

  // ==================== DOMAIN METOTLARI ====================

  /// Extra navigation'ını set et (in-memory kullanım için)
  public void SetExtra(Extra extra)
  {
    if (extra == null)
      throw new ArgumentNullException(nameof(extra));

    Extra = extra;
  }

  /// Miktarı güncelle
  public void UpdateQuantity(int newQuantity, Guid updatedBy)
  {
    if (newQuantity <= 0)
      throw new DomainValidationException("Miktar 0 veya negatif olamaz!", nameof(newQuantity));

    Quantity = newQuantity;
    TotalPrice = CalculateTotalPrice();

    UpdateMetadata(updatedBy);
  }

  /// Birim fiyatı güncelle (admin düzeltmesi için)
  public void UpdateUnitPrice(decimal newUnitPrice, Guid updatedBy)
  {
    if (newUnitPrice < 0)
      throw new DomainValidationException("Birim fiyat 0'dan küçük olamaz!", nameof(newUnitPrice));

    UnitPrice = newUnitPrice;
    TotalPrice = CalculateTotalPrice();

    UpdateMetadata(updatedBy);
  }

  // ==================== PRIVATE YARDIMCILAR ====================

  /// <summary>Fiyat tipine göre toplam tutarı hesapla</summary>
  private decimal CalculateTotalPrice()
  {
    return PriceType == PriceType.Daily
        ? UnitPrice * Quantity * RentalDayCount
        : UnitPrice * Quantity;
  }

}