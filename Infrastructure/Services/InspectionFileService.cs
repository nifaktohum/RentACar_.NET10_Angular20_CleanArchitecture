using Application.Features.Inspections;
using Application.Features.VehicleImages.Dto;
using Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;


namespace Infrastructure.Services;

public sealed class InspectionFileService(
                      IConfiguration _config,
                      ILogger<InspectionFileService> _logger
                    ) : IInspectionFileService
{
  private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".mp4", ".mov" };
  private const long MaxFileSize = 50 * 1024 * 1024; // 50 MB

  public async Task<string> SaveInspectionFileAsync(FileInspecUploadDto _file, CancellationToken cancellationToken = default)
  {
    if (_file.FileStream is null || _file.Length == 0)
      throw new ArgumentException("Dosya seçilmedi.");

    var ext = Path.GetExtension(_file.FileName).ToLowerInvariant();
    if (!AllowedExtensions.Contains(ext))
      throw new ArgumentException("Desteklenmeyen dosya formatı. (JPG, PNG, WEBP, MP4, MOV)");

    if (_file.Length > MaxFileSize)
      throw new ArgumentException("Dosya boyutu 50 MB'ı aşamaz.");

    // ✅ Temizle
    var safeDocNumber = SanitizeForPath(_file.DocumentNumber);
    var safeVehicleInfo = SanitizeForPath(_file.VehicleInfo);
    var typeFolder = _file.IsPickup ? "pickup" : "return";

    // ✅ Klasör yolu: /uploads/inspections/{docNumber}/{type}/
    var webRoot = _config["Storage:WebRootPath"]
                  ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

    var uploadPath = Path.Combine(webRoot, "uploads", "inspections", safeDocNumber, typeFolder);
    if (!Directory.Exists(uploadPath))
      Directory.CreateDirectory(uploadPath);

    // ✅ Dosya adı: {vehicleInfo}-{docNumber}_{5haneli}
    var uniqueSuffix = Guid.NewGuid().ToString("N")[..6];
    var finalFileName = $"{safeVehicleInfo}-{safeDocNumber}_{uniqueSuffix}{ext}";
    var filePath = Path.Combine(uploadPath, finalFileName);

    using (var stream = new FileStream(filePath, FileMode.Create))
    {
      await _file.FileStream.CopyToAsync(stream, cancellationToken);
    }

    _logger.LogInformation("📷 Ekspertiz dosyası kaydedildi: {FileName}", finalFileName);

    return $"/uploads/inspections/{safeDocNumber}/{typeFolder}/{finalFileName}";
  }

  // Dosya adından güvenli path üret
  private static string SanitizeForPath(string input)
  {
    if (string.IsNullOrWhiteSpace(input)) return "unknown";
    var invalidChars = Path.GetInvalidFileNameChars();
    var cleaned = string.Join("-", input.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
    return cleaned.Replace(" ", "-").ToUpperInvariant();
  }

  public void DeleteInspectionFile(string relativeUrl)
  {
    if (string.IsNullOrWhiteSpace(relativeUrl)) return;

    var webRoot = _config["Storage:WebRootPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
    var filePath = Path.Combine(webRoot, relativeUrl.TrimStart('/'));

    if (File.Exists(filePath))
      File.Delete(filePath);
  }
}
