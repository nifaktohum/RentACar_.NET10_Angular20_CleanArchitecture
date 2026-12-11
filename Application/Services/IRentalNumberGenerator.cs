namespace Application.Services;

public interface IRentalNumberGenerator
{
  Task<string> GenerateAsync(CancellationToken cancellationToken = default);
}
