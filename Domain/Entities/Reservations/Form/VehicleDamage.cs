using Domain.Abstractions;
using Domain.Exceptions;

namespace Domain.Entities.Reservations.Form;

public sealed class VehicleDamage : BaseEntity
{
  private VehicleDamage() : base(Guid.Empty) { }

  public VehicleDamage(
      Guid vehicleInspectionId,
      string location,
      string severity,
      string? description,
      string? photoUrl,
      Guid createdBy,
      bool isPreExisting = false,
      decimal? estimatedCost = null) : base(createdBy)
  {
    SetId(Guid.NewGuid());
    
    if (vehicleInspectionId == Guid.Empty)
      throw new DomainValidationException("Ekspertiz kaydı ID boş olamaz!");

    if (string.IsNullOrWhiteSpace(location))
      throw new DomainValidationException("Hasar konumu boş olamaz!");

    if (string.IsNullOrWhiteSpace(severity))
      throw new DomainValidationException("Hasar şiddeti boş olamaz!");

    if (estimatedCost is < 0)
      throw new DomainValidationException("Tahmini hasar tutarı negatif olamaz!");
      
    VehicleInspectionId = vehicleInspectionId;
    Location = location.Trim();
    Severity = severity.Trim();
    Description = description?.Trim();
    PhotoUrl = photoUrl?.Trim();
    IsPreExisting = isPreExisting;
    EstimatedCost = estimatedCost;
  }

  public Guid VehicleInspectionId { get; private set; }
  public string Location { get; private set; } = null!;
  public string Severity { get; private set; } = null!;
  public string? Description { get; private set; }
  public string? PhotoUrl { get; private set; }
  public bool IsPreExisting { get; private set; }
  public decimal? EstimatedCost { get; private set; }

  public VehicleInspection VehicleInspection { get; private set; } = null!;

  public void UpdateDamage(
      string location,
      string severity,
      string? description,
      string? photoUrl,
      bool isPreExisting,
      decimal? estimatedCost,
      Guid updatedBy)
  {
    if (string.IsNullOrWhiteSpace(location))
      throw new DomainValidationException("Hasar konumu boş olamaz!");

    if (string.IsNullOrWhiteSpace(severity))
      throw new DomainValidationException("Hasar şiddeti boş olamaz!");

    if (estimatedCost is < 0)
      throw new DomainValidationException("Tahmini hasar tutarı negatif olamaz!");

    Location = location.Trim();
    Severity = severity.Trim();
    Description = description?.Trim();
    PhotoUrl = photoUrl?.Trim();
    IsPreExisting = isPreExisting;
    EstimatedCost = estimatedCost;
    UpdateMetadata(updatedBy);
  }
}