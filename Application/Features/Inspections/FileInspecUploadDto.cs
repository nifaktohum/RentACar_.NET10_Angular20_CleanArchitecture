namespace Application.Features.Inspections;

public sealed record FileInspecUploadDto(
        Stream FileStream,      // Dosya akışı
        string FileName,        // Dosya adı
        string ContentType,     // MIME içerik tipi (Örn: image/jpeg, application/pdf)
        long Length,            // Dosya boyutu (byte)
        string DocumentNumber,  // Rezervasyon/Kiralama No (Örn: RNT-2026-00001)
        string VehicleInfo,     // Marka-Model (Örn: BMW-X5)
        bool IsPickup           // true: pickup, false: return
);

public sealed record UploadedFileInfo(string RelativeUrl, string FileName);