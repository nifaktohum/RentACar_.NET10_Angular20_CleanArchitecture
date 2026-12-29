namespace Application.Common.Models;

public sealed class InspectionPdfModel
{
  // Belge
  public string DocumentNumber { get; set; } = "";
  public DateTimeOffset InspectionDate { get; set; }

  // Müşteri
  public string CustomerFullName { get; set; } = "";
  public string CustomerPhone { get; set; } = "";
  public string CustomerEmail { get; set; } = "";

  // Araç
  public string VehicleBrand { get; set; } = "";
  public string VehicleModel { get; set; } = "";
  public string VehiclePlate { get; set; } = "";

  // Şube & personel
  public string PickupBranchName { get; set; } = "";
  public string? ReturnBranchName { get; set; }
  public string StaffName { get; set; } = "";

  // Ekspertiz
  public int Kilometer { get; set; }
  public int FuelLevel { get; set; }
  public string? Notes { get; set; }
  public string? CustomerSignatureBase64 { get; set; }

  // Listeler
  public List<PdfDamage> Damages { get; set; } = new();
  public List<PdfPhoto> Photos { get; set; } = new();
  public List<PdfExtra> Extras { get; set; } = new();

  // Tarihler
  public DateTimeOffset? PlannedStartDate { get; set; }
  public DateTimeOffset? PlannedEndDate { get; set; }
  public DateTimeOffset? ActualPickupAt { get; set; }
  public DateTimeOffset? ActualReturnAt { get; set; }

  public DateTimeOffset CreatedAt { get; set; }
  public string? CreatedByName { get; set; }

  // ==================== FİNANSAL ====================
  public decimal DailyPrice { get; set; }
  public int TotalDays { get; set; }
  public decimal TotalPrice { get; set; }
  public decimal DepositAmount { get; set; }
  public decimal RemainingAmount { get; set; }
  public decimal ExtrasTotalPrice { get; set; }

  public string? ProtectionPackageName { get; set; }
  public decimal ProtectionDailyPrice { get; set; }
  public decimal ProtectionTotalPrice { get; set; }
  public decimal? ProtectionDeductibleAmount { get; set; }

  public decimal? BillablePrice { get; set; }
  public bool IsDepositPaid { get; set; }
  public bool IsFullPaid { get; set; }

  // ==================== İADE DURUMU ====================
  public bool IsOverdue { get; set; }
  public int OverdueDays { get; set; }
}

// _________________________________________________ //

public sealed class PdfDamage
{
  public string Location { get; set; } = "";
  public string Severity { get; set; } = "";
  public string? Description { get; set; }
  public bool IsPreExisting { get; set; }
  public decimal? EstimatedCost { get; set; }
}

public sealed class PdfPhoto
{
  public string Category { get; set; } = "";
  public string PhotoUrl { get; set; } = "";
  public string? Caption { get; set; }
}

public sealed class PdfExtra
{
  public string Name { get; set; } = "";
  public int Quantity { get; set; }
  public decimal? TotalPrice { get; set; }
}