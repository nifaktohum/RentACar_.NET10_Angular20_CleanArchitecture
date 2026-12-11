using Domain.Abstractions;
using Domain.Entities.Rentals; // ✅ YENİ EKLENDİ
using Domain.Entities.Reservations.Enum;
using Domain.Exceptions;

namespace Domain.Entities.Reservations.Form;

public sealed class VehicleInspection : BaseEntity
{
  private readonly List<VehicleDamage> _damages = new();
  private readonly List<InspectionPhoto> _photos = new();

  private VehicleInspection() : base(Guid.Empty) { }

  // ✅ Constructor güncellendi: reservationId ve rentalId nullable oldu
  private VehicleInspection(
        Guid? reservationId,
        Guid? rentalId,
        InspectionType type,
        int kilometer,
        int fuelLevel,
        string? notes,
        Guid createdBy) : base(createdBy)
  {

    if (reservationId is null && rentalId is null)
      throw new DomainValidationException("Ekspertiz bir Rezervasyon veya Kiralamaya bağlı olmalıdır!");

    if (reservationId is not null && rentalId is not null)
      throw new DomainValidationException("Ekspertiz aynı anda hem Rezervasyona hem Kiralamaya bağlanamaz!");

    if (kilometer < 0)
      throw new DomainValidationException("Kilometre negatif olamaz!");

    if (fuelLevel < 0 || fuelLevel > 100)
      throw new DomainValidationException("Yakıt seviyesi 0-100 arasında olmalıdır!");

    ReservationId = reservationId;
    RentalId = rentalId;
    Type = type;
    Kilometer = kilometer;
    FuelLevel = fuelLevel;
    Notes = notes?.Trim();
  }

  // ==================== FACTORY METOTLARI ====================

  public static VehicleInspection CreatePickupForReservation(
      Guid reservationId, int kilometer, int fuelLevel, string? notes, Guid createdBy)
  {
    var inspection = new VehicleInspection(reservationId, null, InspectionType.Pickup, kilometer, fuelLevel, notes, createdBy);
    inspection.SetId(Guid.NewGuid());
    return inspection;
  }

  public static VehicleInspection CreateReturnForReservation(
      Guid reservationId, int returnKilometer, int fuelLevel, string? notes, Guid createdBy)
      => new(reservationId, null, InspectionType.Return, returnKilometer, fuelLevel, notes, createdBy);

  public static VehicleInspection CreatePickupForRental(
      Guid rentalId, int kilometer, int fuelLevel, string? notes, Guid createdBy)
  {
    var inspection = new VehicleInspection(null, rentalId, InspectionType.Pickup, kilometer, fuelLevel, notes, createdBy);
    inspection.SetId(Guid.NewGuid()); // ✅ Id'yi manuel ata
    return inspection;
  }
  public static VehicleInspection CreateReturnForRental(
      Guid rentalId, int returnKilometer, int fuelLevel, string? notes, Guid createdBy)
      => new(null, rentalId, InspectionType.Return, returnKilometer, fuelLevel, notes, createdBy);

  // ==================== PROPERTIES ====================

  public Guid? ReservationId { get; private set; }
  public Guid? RentalId { get; private set; }

  public InspectionType Type { get; private set; }
  public int Kilometer { get; private set; }
  public int FuelLevel { get; private set; }
  public string? Notes { get; private set; }
  public string? CustomerSignatureBase64 { get; private set; }
  public string? VideoUrl { get; private set; }

  public Reservation? Reservation { get; private set; }
  public Rental? Rental { get; private set; }

  public IReadOnlyCollection<VehicleDamage> Damages => _damages.AsReadOnly();
  public IReadOnlyCollection<InspectionPhoto> Photos => _photos.AsReadOnly();

  // ... (Diğer metotlarınız: AddDamage, AddPhoto, SetSignature, SetVideoUrl aynı kalacak) ...

  public void AddDamage(VehicleDamage damage, Guid updatedBy)
  {
    if (damage == null) throw new ArgumentNullException(nameof(damage));
    _damages.Add(damage);
    UpdateMetadata(updatedBy);
  }

  public void AddPhoto(InspectionPhoto photo, Guid updatedBy)
  {
    if (photo == null) throw new ArgumentNullException(nameof(photo));
    _photos.Add(photo);
    UpdateMetadata(updatedBy);
  }

  public void SetSignature(string base64Signature, Guid updatedBy)
  {
    if (string.IsNullOrWhiteSpace(base64Signature))
      throw new DomainValidationException("İmza boş olamaz!");
    CustomerSignatureBase64 = base64Signature;
    UpdateMetadata(updatedBy);
  }

  public void SetVideoUrl(string videoUrl, Guid updatedBy)
  {
    if (string.IsNullOrWhiteSpace(videoUrl))
      throw new DomainValidationException("Video URL boş olamaz!");
    VideoUrl = videoUrl.Trim();
    UpdateMetadata(updatedBy);
  }
}