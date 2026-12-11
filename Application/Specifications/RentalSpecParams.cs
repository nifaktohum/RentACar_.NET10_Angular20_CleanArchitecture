using Application.Common.Paging;
using Domain.Entities.Rentals;

namespace Application.Specifications;

public record RentalSpecParams : BasePagedRequest
{
  // ============ SIRALAMA ============
  private string? _sort;
  public string? Sort
  {
    get => _sort;
    set => _sort = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLower();
  }

  // ============ MÜŞTERİ FİLTRESİ ============
  private Guid? _customerId;
  public Guid? CustomerId
  {
    get => _customerId;
    set => _customerId = value != Guid.Empty ? value : null;
  }

  // ============ ARAÇ FİLTRESİ ============
  private Guid? _vehicleId;
  public Guid? VehicleId
  {
    get => _vehicleId;
    set => _vehicleId = value != Guid.Empty ? value : null;
  }

  // ============ ŞUBE FİLTRESİ ============
  private Guid? _pickupBranchId;
  public Guid? PickupBranchId
  {
    get => _pickupBranchId;
    set => _pickupBranchId = value != Guid.Empty ? value : null;
  }

  // ============ DURUM FİLTRESİ ============
  private RentalStatus? _status;
  public RentalStatus? Status
  {
    get => _status;
    set => _status = value;
  }

  // ============ ÇOKLU DURUM FİLTRESİ ============
  private List<RentalStatus> _statuses = [];
  public List<RentalStatus> Statuses
  {
    get => _statuses;
    set
    {
      if (value == null || value.Count == 0) { _statuses = []; return; }
      if (value.All(v => Enum.IsDefined(typeof(RentalStatus), v)))
        _statuses = value.Distinct().ToList();
      else
        _statuses = [];
    }
  }

  // ============ TARİH FİLTRELERİ ============
  private DateTimeOffset? _startDate;
  public DateTimeOffset? StartDate
  {
    get => _startDate;
    set => _startDate = value != null && DateTimeOffset.TryParse(value.ToString(), out var result) ? result : null;
  }

  private DateTimeOffset? _endDate;
  public DateTimeOffset? EndDate
  {
    get => _endDate;
    set => _endDate = value != null && DateTimeOffset.TryParse(value.ToString(), out var result) ? result : null;
  }

  // ============ GENEL ARAMA ============
  private string? _searchTerm;
  public string? SearchTerm
  {
    get => _searchTerm;
    set => _searchTerm = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
  }

  // ============ AKTİFLİK ============
  private bool? _isActive;
  public bool? IsActive
  {
    get => _isActive;
    set => _isActive = value != null && bool.TryParse(value.ToString(), out var result) ? result : null;
  }

  // ============ KİRALAMA NUMARASI ============
  private string? _rentalNumber;
  public string? RentalNumber
  {
    get => _rentalNumber;
    set => _rentalNumber = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
  }
}
