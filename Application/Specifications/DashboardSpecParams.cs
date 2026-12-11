using Application.Common.Paging;

namespace Application.Specifications;

public record class DashboardSpecParams : BasePagedRequest
{
  // ============ SON REZERVASYONLAR İÇİN ============
  private int? _recentCount;
  public int? RecentCount
  {
    get => _recentCount;
    set => _recentCount = value is > 0 and <= 50 ? value : null; // max 50
  }

  // ============ YAKLAŞAN TESLİMLER İÇİN ============
  private int? _upcomingDays;
  public int? UpcomingDays
  {
    get => _upcomingDays;
    set => _upcomingDays = value is > 0 and <= 30 ? value : null; // max 30 gün
  }

  // ============ TARİH ARALIĞI (Gelir/Grafik için) ============
  private DateTimeOffset? _startDate;
  public DateTimeOffset? StartDate
  {
    get => _startDate;
    set => _startDate = value?.ToUniversalTime();
  }

  private DateTimeOffset? _endDate;
  public DateTimeOffset? EndDate
  {
    get => _endDate;
    set => _endDate = value?.ToUniversalTime();
  }

  // ============ SIRALAMA ============
  private string? _sort;
  public string? Sort
  {
    get => _sort;
    set => _sort = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLower();
  }

  // ============ DURUM FİLTRESİ (Araç dağılımı için) ============
  private bool? _includeInactive;
  public bool? IncludeInactive
  {
    get => _includeInactive;
    set => _includeInactive = value;
  }
}