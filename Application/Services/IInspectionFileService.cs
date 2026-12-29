using Application.Features.Inspections;

namespace Application.Services;

public interface IInspectionFileService
{
  /// Ekspertiz için dosya yükler ve relative URL döner.
  Task<string> SaveInspectionFileAsync(FileInspecUploadDto file, CancellationToken cancellationToken = default);

  void DeleteInspectionFile(string relativeUrl);

}


// public sealed record FileInspecUploadDto(
//         Stream FileStream,      // Dosya akışı
//         string FileName,        // Dosya adı
//         string ContentType,     // MIME içerik tipi (Örn: image/jpeg, application/pdf)
//         long Length,            // Dosya boyutu (byte)
//         string DocumentNumber,  // Rezervasyon/Kiralama No (Örn: RNT-2026-00001)
//         string VehicleInfo      // Marka-Model (Örn: BMW-X5)
// );