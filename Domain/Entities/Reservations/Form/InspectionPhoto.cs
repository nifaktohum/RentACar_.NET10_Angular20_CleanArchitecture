using Domain.Abstractions;
using Domain.Exceptions;

namespace Domain.Entities.Reservations.Form;

public sealed class InspectionPhoto : BaseEntity
{
  private InspectionPhoto() : base(Guid.Empty) { }

  public InspectionPhoto(
      Guid vehicleInspectionId,
      string category,
      string photoUrl,
      Guid createdBy,
      string? caption = null,
      int sortOrder = 0) : base(createdBy)
  {
    SetId(Guid.NewGuid());
    
    if (vehicleInspectionId == Guid.Empty)
      throw new DomainValidationException("Ekspertiz kaydı ID boş olamaz!");

    if (string.IsNullOrWhiteSpace(category))
      throw new DomainValidationException("Fotoğraf kategorisi boş olamaz!");

    if (string.IsNullOrWhiteSpace(photoUrl))
      throw new DomainValidationException("Fotoğraf URL boş olamaz!");

    VehicleInspectionId = vehicleInspectionId;
    Category = category.Trim();
    PhotoUrl = photoUrl.Trim();
    Caption = caption?.Trim();
    SortOrder = sortOrder;
  }

  public Guid VehicleInspectionId { get; private set; }
  public string Category { get; private set; } = null!;
  public string PhotoUrl { get; private set; } = null!;
  public string? Caption { get; private set; }
  public int SortOrder { get; private set; }

  public VehicleInspection VehicleInspection { get; private set; } = null!;
}