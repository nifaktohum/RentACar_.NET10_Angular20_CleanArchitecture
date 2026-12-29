using Domain.Repositories;
using GenericRepository;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Application.Features.Rentals.Jobs;

public sealed class MarkOverdueRentalsJob(
                      IRentalRepository _rentalRepo,
                      IUnitOfWork _unit,
                      IConfiguration _config,
                      ILogger<MarkOverdueRentalsJob> _logger
                    )
{
  public async Task ExecuteAsync(CancellationToken token)
  {
    try
    {
      var now = DateTimeOffset.UtcNow;

      var overdueRentals = await _rentalRepo.GetOverdueActiveRentalsAsync(now, token);
      if (overdueRentals.Count == 0) return;

      var systemUserId = Guid.Parse(_config["SeedData:AdminUserId"]!);

      foreach (var rental in overdueRentals)
      {
        rental.MarkAsOverdue(systemUserId);
      }

      await _unit.SaveChangesAsync(token);

      _logger.LogInformation("🕒 {Count} adet gecikmiş kiralama 'Overdue' olarak işaretlendi.", overdueRentals.Count);

    }
    catch (Exception ex)
    {
      _logger.LogError(ex, "❌ Gecikmiş kiralamalar işaretlenirken hata oluştu.");
    }
  }

}