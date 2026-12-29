// Infrastructure/Services/InspectionPdfService.cs
using System.Globalization;
using Application.Common.Models;
using Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Services;

public sealed class InspectionPdfService(
    IWebHostEnvironment _env,
    ILogger<InspectionPdfService> _logger
) : IInspectionPdfService
{
  private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");
  private const int MaxPhotoCount = 8; // 4x2 ızgara için uyumlu (gerekirse 6 yapabilirsin)

  public byte[] GeneratePickupPdf(InspectionPdfModel model)
      => GeneratePdf(model, "ARAÇ TESLİM TUTANAĞI", InspectionMode.Pickup);

  public byte[] GenerateReturnPdf(InspectionPdfModel model)
      => GeneratePdf(model, "ARAÇ İADE TUTANAĞI", InspectionMode.Return);

  private byte[] GeneratePdf(InspectionPdfModel m, string title, InspectionMode mode)
  {
    var photoItems = PreparePhotoItems(m.Photos);
    var signatureBytes = PrepareSignatureBytes(m.CustomerSignatureBase64);
    var fontFamily = ResolveFontFamily();

    var doc = Document.Create(container =>
    {
      container.Page(page =>
      {
        page.Size(PageSizes.A4);
        page.Margin(28);
        page.DefaultTextStyle(x => x.FontSize(9).FontFamily(fontFamily));

        page.Header().Element(ComposeHeader(title, m));
        page.Content().Element(ComposeContent(m, mode, photoItems, signatureBytes));
        page.Footer().Element(ComposeFooter(m));
      });
    });

    return doc.GeneratePdf();
  }

  private static Action<IContainer> ComposeHeader(string title, InspectionPdfModel m) => container =>
  {
    container.Column(col =>
    {
      col.Item().Row(row =>
      {
        row.RelativeItem().Column(c =>
        {
          c.Item().Text("RentCar").FontSize(16).Bold().FontColor(Colors.Blue.Darken2);
          c.Item().Text("Araç Kiralama Hizmetleri").FontSize(8).FontColor(Colors.Grey.Darken1);
        });

        row.ConstantItem(185).AlignRight().Column(c =>
        {
          c.Item().Text(title).FontSize(11).Bold();
          c.Item().Text($"Belge No: {m.DocumentNumber}").FontSize(7).FontColor(Colors.Grey.Darken1);
          c.Item().Text($"Tarih: {FormatDateTime(m.InspectionDate)}")
              .FontSize(7).FontColor(Colors.Grey.Darken1);
        });
      });

      col.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
    });
  };

  private static Action<IContainer> ComposeContent(
      InspectionPdfModel m,
      InspectionMode mode,
      IReadOnlyList<PreparedPhoto> photoItems,
      byte[]? signatureBytes) => container =>
  {
    container.Column(col =>
    {
      col.Spacing(8);

      ComposeCustomerAndVehicle(col, m);
      col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);

      ComposeMetrics(col, m);
      ComposeNotes(col, m.Notes);
      ComposeDamages(col, m.Damages, mode);
      ComposePhotos(col, m.Photos.Count, photoItems);
      ComposeExtras(col, m.Extras);
      ComposeProtection(col, m);
      ComposeFinancialSummary(col, m);
      ComposeDates(col, m);
      ComposeSignature(col, mode, signatureBytes);
    });
  };

  private static void ComposeCustomerAndVehicle(ColumnDescriptor col, InspectionPdfModel m)
  {
    col.Item().Row(row =>
    {
      row.RelativeItem().Column(c =>
      {
        c.Item().Text("MÜŞTERİ").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
        c.Item().Text(m.CustomerFullName).FontSize(9);
        c.Item().Text(m.CustomerPhone).FontSize(8).FontColor(Colors.Grey.Darken1);
        c.Item().Text(m.CustomerEmail).FontSize(8).FontColor(Colors.Grey.Darken1);
      });

      var branchText = string.IsNullOrWhiteSpace(m.ReturnBranchName) || m.PickupBranchName == m.ReturnBranchName
          ? m.PickupBranchName
          : $"{m.PickupBranchName} -> {m.ReturnBranchName}";

      row.RelativeItem().Column(c =>
      {
        c.Item().Text("ARAÇ").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
        c.Item().Text($"{m.VehicleBrand} {m.VehicleModel}").FontSize(9);
        c.Item().Text($"Plaka: {m.VehiclePlate}").FontSize(8);
        c.Item().Text($"Şube: {branchText}").FontSize(8);
      });
    });
  }

  private static void ComposeMetrics(ColumnDescriptor col, InspectionPdfModel m)
  {
    col.Item().Row(row =>
    {
      row.RelativeItem().Column(c =>
      {
        c.Item().Text("KİLOMETRE").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
        c.Item().Text($"{m.Kilometer.ToString("N0", TrCulture)} km").FontSize(12).Bold();
      });

      row.RelativeItem().Column(c =>
      {
        c.Item().Text("YAKIT").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
        c.Item().Text($"%{m.FuelLevel}").FontSize(12).Bold();
      });

      row.RelativeItem().Column(c =>
      {
        c.Item().Text("PERSONEL").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
        c.Item().Text(string.IsNullOrWhiteSpace(m.StaffName) ? "-" : m.StaffName).FontSize(9);
      });
    });
  }

  private static void ComposeNotes(ColumnDescriptor col, string? notes)
  {
    if (string.IsNullOrWhiteSpace(notes))
      return;

    col.Item().PaddingTop(4).Column(c =>
    {
      c.Item().Text("NOTLAR").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
      c.Item().Text(notes).FontSize(8).FontColor(Colors.Grey.Darken2);
    });
  }

  private static void ComposeDamages(ColumnDescriptor col, IReadOnlyList<PdfDamage> damages, InspectionMode mode)
  {
    col.Item().PaddingTop(6).Column(c =>
    {
      c.Item().Text($"HASARLAR ({damages.Count})").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);

      if (damages.Count == 0)
      {
        c.Item().Text("Hasar tespit edilmedi.").FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
        return;
      }

      c.Item().Table(table =>
      {
        table.ColumnsDefinition(columns =>
        {
          columns.ConstantColumn(75);
          columns.ConstantColumn(52);
          columns.RelativeColumn();
          columns.ConstantColumn(52);
          columns.ConstantColumn(85);
        });

        table.Header(h =>
        {
          h.Cell().Element(CellHeader).Text("Konum").FontSize(7).Bold();
          h.Cell().Element(CellHeader).Text("Şiddet").FontSize(7).Bold();
          h.Cell().Element(CellHeader).Text("Açıklama").FontSize(7).Bold();
          h.Cell().Element(CellHeader).Text("Önceden").FontSize(7).Bold();
          h.Cell().Element(CellHeader).AlignRight().Text("Tutar").FontSize(7).Bold();
        });

        foreach (var d in damages)
        {
          var isNewInReturn = mode == InspectionMode.Return && !d.IsPreExisting;
          var bgColor = isNewInReturn ? Colors.Red.Lighten5 : Colors.White;

          table.Cell().Element(x => CellBody(x, bgColor)).Text(d.Location).FontSize(7);
          table.Cell().Element(x => CellBody(x, bgColor)).Text(SeverityLabel(d.Severity)).FontSize(7);
          table.Cell().Element(x => CellBody(x, bgColor))
              .Text(string.IsNullOrWhiteSpace(d.Description) ? "-" : d.Description).FontSize(7);
          table.Cell().Element(x => CellBody(x, bgColor)).Text(d.IsPreExisting ? "Evet" : "Hayır").FontSize(7);
          table.Cell().Element(x => CellBody(x, bgColor)).AlignRight()
              .Text(d.EstimatedCost.HasValue ? FormatTry(d.EstimatedCost.Value) : "-").FontSize(7);
        }
      });
    });
  }

  private static void ComposePhotos(ColumnDescriptor col, int totalPhotoCount, IReadOnlyList<PreparedPhoto> photoItems)
  {
    if (photoItems.Count == 0)
      return;

    col.Item().PaddingTop(6).Column(c =>
    {
      // Başlık + rozet (Fotoğraflar [6])
      c.Item().Row(row =>
      {
        row.AutoItem().AlignMiddle().Text("FOTOĞRAFLAR").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
        row.AutoItem().PaddingLeft(5).AlignMiddle()
            .Background(Colors.Grey.Darken3)
            .PaddingHorizontal(5).PaddingVertical(1)
            .Text(totalPhotoCount.ToString(TrCulture))
            .FontSize(7).Bold().FontColor(Colors.White);
      });

      // 4 sütunlu kart ızgarası + alttan karartmalı overlay etiket
      c.Item().PaddingTop(6).Table(table =>
      {
        table.ColumnsDefinition(columns =>
        {
          columns.RelativeColumn();
          columns.RelativeColumn();
          columns.RelativeColumn();
          columns.RelativeColumn();
        });

        foreach (var rowItems in photoItems.Chunk(4))
        {
          foreach (var item in rowItems)
          {
            table.Cell().Padding(3).Element(card =>
            {
              card.Height(78)
                  .Border(0.6f).BorderColor(Colors.Grey.Lighten1)
                  .Layers(layers =>
                  {
                    layers.PrimaryLayer()
                        .Image(item.Bytes)
                        .FitArea();

                    layers.Layer()
                        .AlignBottom()
                        .Height(24)
                        .Background(Colors.Black.WithAlpha(0.58f))
                        .PaddingHorizontal(6)
                        .AlignLeft().AlignMiddle()
                        .Text(item.Label)
                        .FontSize(7.5f)
                        .Bold()
                        .FontColor(Colors.White);
                  });
            });
          }

          for (var i = rowItems.Length; i < 4; i++)
            table.Cell().Padding(3);
        }
      });
    });
  }

  private static void ComposeExtras(ColumnDescriptor col, IReadOnlyList<PdfExtra> extras)
  {
    if (extras.Count == 0)
      return;

    col.Item().PaddingTop(6).Column(c =>
    {
      c.Item().Text($"EKSTRALAR ({extras.Count})").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
      foreach (var e in extras)
      {
        c.Item().Row(r =>
        {
          r.RelativeItem().Text($"{e.Name} × {e.Quantity}").FontSize(8);
          r.ConstantItem(85).AlignRight()
              .Text(e.TotalPrice.HasValue ? FormatTry(e.TotalPrice.Value) : "-").FontSize(8);
        });
      }
    });
  }

  private static void ComposeProtection(ColumnDescriptor col, InspectionPdfModel m)
  {
    if (string.IsNullOrWhiteSpace(m.ProtectionPackageName))
      return;

    col.Item().PaddingTop(6).Column(c =>
    {
      c.Item().Text("KORUMA PAKETİ").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);

      c.Item().PaddingTop(2).Row(r =>
      {
        r.RelativeItem().Text(m.ProtectionPackageName).FontSize(9).Bold();
        r.ConstantItem(115).AlignRight()
            .Text(m.ProtectionTotalPrice > 0 ? FormatTry(m.ProtectionTotalPrice) : "Ücretsiz")
            .FontSize(9).Bold();
      });

      if (m.ProtectionDailyPrice > 0)
      {
        var days = Math.Max(m.TotalDays, 1);
        c.Item().PaddingTop(1)
            .Text($"Günlük: {FormatTry(m.ProtectionDailyPrice)} × {days} gün")
            .FontSize(7).FontColor(Colors.Grey.Darken1);
      }

      if (m.ProtectionDeductibleAmount.HasValue)
      {
        c.Item().PaddingTop(1)
            .Text($"Muafiyet: {FormatTry(m.ProtectionDeductibleAmount.Value)}")
            .FontSize(7).FontColor(Colors.Grey.Darken1);
      }
    });
  }

  private static void ComposeFinancialSummary(ColumnDescriptor col, InspectionPdfModel m)
  {
    col.Item().PaddingTop(8).Column(c =>
    {
      c.Item().Text("FİNANSAL ÖZET").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);

      void PriceRow(string label, string value, bool bold = false, string? color = null)
      {
        c.Item().PaddingTop(2).Row(r =>
        {
          r.RelativeItem().Text(text =>
          {
            var span = text.Span(label).FontSize(bold ? 9 : 8);
            if (bold) span.Bold();
            if (color is not null) span.FontColor(color);
          });

          r.ConstantItem(135).AlignRight().Text(text =>
          {
            var span = text.Span(value).FontSize(bold ? 9 : 8);
            if (bold) span.Bold();
            if (color is not null) span.FontColor(color);
          });
        });
      }

      var days = Math.Max(m.TotalDays, 1);
      PriceRow("Araç Kiralama", $"{FormatTry(m.DailyPrice)} × {days} gün");

      if (m.ExtrasTotalPrice > 0)
        PriceRow("Ekstralar Toplamı", FormatTry(m.ExtrasTotalPrice));

      if (m.ProtectionTotalPrice > 0)
        PriceRow("Koruma Paketi", FormatTry(m.ProtectionTotalPrice));

      c.Item().PaddingTop(2).LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);
      PriceRow("TOPLAM", FormatTry(m.TotalPrice), bold: true);

      if (m.DepositAmount > 0)
        PriceRow(m.IsDepositPaid ? "Depozito (Ödendi)" : "Depozito", FormatTry(m.DepositAmount));

      if (m.RemainingAmount > 0)
        PriceRow(m.IsFullPaid ? "Kalan Tutar (Ödendi)" : "Kalan Tutar", FormatTry(m.RemainingAmount));

      if (m.BillablePrice.HasValue && m.BillablePrice.Value != m.TotalPrice)
      {
        var diffColor = m.BillablePrice.Value < m.TotalPrice
            ? Colors.Green.Darken2
            : Colors.Red.Darken1;
        PriceRow("Faturalandırılan", FormatTry(m.BillablePrice.Value), bold: true, color: diffColor);
      }
    });
  }

  private static void ComposeDates(ColumnDescriptor col, InspectionPdfModel m)
  {
    col.Item().PaddingTop(6).Column(c =>
    {
      c.Item().Text("TARİHLER").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);

      void DateRow(string label, DateTimeOffset value)
      {
        c.Item().PaddingTop(2).Row(r =>
        {
          r.RelativeItem().Text(label).FontSize(8).FontColor(Colors.Grey.Darken1);
          r.ConstantItem(125).AlignRight().Text(FormatDateTime(value)).FontSize(8);
        });
      }

      if (m.PlannedStartDate.HasValue) DateRow("Planlanan Başlangıç", m.PlannedStartDate.Value);
      if (m.PlannedEndDate.HasValue) DateRow("Planlanan Bitiş", m.PlannedEndDate.Value);
      if (m.ActualPickupAt.HasValue) DateRow("Fiili Teslim", m.ActualPickupAt.Value);
      if (m.ActualReturnAt.HasValue) DateRow("Fiili İade", m.ActualReturnAt.Value);

      var overdueDays = ResolveOverdueDays(m);
      if (overdueDays > 0)
      {
        c.Item().PaddingTop(4)
            .Text($"GECİKMİŞ İADE: {overdueDays} gün")
            .FontSize(9).Bold().FontColor(Colors.Red.Darken1);
      }
    });
  }

  private static int ResolveOverdueDays(InspectionPdfModel m)
  {
    if (m.IsOverdue && m.OverdueDays > 0)
      return m.OverdueDays;

    if (m.PlannedEndDate.HasValue && m.ActualReturnAt.HasValue && m.ActualReturnAt.Value > m.PlannedEndDate.Value)
      return Math.Max(1, (int)Math.Ceiling((m.ActualReturnAt.Value - m.PlannedEndDate.Value).TotalDays));

    return 0;
  }

  private static void ComposeSignature(ColumnDescriptor col, InspectionMode mode, byte[]? signatureBytes)
  {
    col.Item().PaddingTop(10).Column(c =>
    {
      c.Item().Text("MÜŞTERİ İMZASI").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);

      if (signatureBytes is { Length: > 0 })
      {
        c.Item()
            .PaddingTop(4)
            .Height(60)
            .Width(200)
            .Border(0.5f).BorderColor(Colors.Grey.Lighten2)
            .AlignLeft().AlignMiddle()
            .Image(signatureBytes)
            .FitArea();
      }
      else
      {
        c.Item().PaddingTop(18).Width(200).LineHorizontal(0.8f).LineColor(Colors.Grey.Darken1);
      }

      var approvalText = mode == InspectionMode.Return
          ? "Yukarıda belirtilen araç durumunu ve ekstraları iade ettiğimi onaylıyorum."
          : "Yukarıda belirtilen araç durumunu ve ekstraları teslim aldığımı onaylıyorum.";

      c.Item().PaddingTop(4).Text(approvalText).FontSize(7).FontColor(Colors.Grey.Darken1);
    });
  }

  private static Action<IContainer> ComposeFooter(InspectionPdfModel m) => container =>
  {
    container.Column(col =>
    {
      col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);
      col.Item().PaddingTop(4).Row(row =>
      {
        row.RelativeItem().Column(c =>
        {
          c.Item()
              .Text("Bu belge RentCar tarafından düzenlenmiştir. Müşteri bir nüsha teslim almıştır.")
              .FontSize(7).FontColor(Colors.Grey.Darken1);

          if (!string.IsNullOrWhiteSpace(m.CreatedByName))
          {
            c.Item()
                .Text($"Düzenleyen: {m.CreatedByName} ({FormatDateTime(m.CreatedAt)})")
                .FontSize(7).FontColor(Colors.Grey.Darken1);
          }
        });

        row.ConstantItem(60).AlignRight().Text(text =>
        {
          text.CurrentPageNumber().FontSize(7);
          text.Span(" / ").FontSize(7);
          text.TotalPages().FontSize(7);
        });
      });
    });
  };

  private List<PreparedPhoto> PreparePhotoItems(IEnumerable<PdfPhoto>? photos)
  {
    if (photos is null)
      return [];

    var result = new List<PreparedPhoto>();
    foreach (var photo in photos.Take(MaxPhotoCount))
    {
      var bytes = TryReadPhotoBytes(photo.PhotoUrl);
      if (bytes is { Length: > 0 } && LooksLikeImage(bytes))
      {
        var label = string.IsNullOrWhiteSpace(photo.Category) ? "-" : photo.Category;
        result.Add(new PreparedPhoto(label, bytes));
      }
      else
      {
        _logger.LogWarning("Fotoğraf PDF'e eklenemedi. Category={Category}, Url={Url}", photo.Category, photo.PhotoUrl);
      }
    }

    return result;
  }

  private byte[]? PrepareSignatureBytes(string? base64Input)
  {
    if (string.IsNullOrWhiteSpace(base64Input))
      return null;

    try
    {
      var commaIndex = base64Input.IndexOf(',');
      var pure = commaIndex >= 0 ? base64Input[(commaIndex + 1)..].Trim() : base64Input.Trim();
      var bytes = Convert.FromBase64String(pure);

      if (!LooksLikeImage(bytes))
      {
        _logger.LogWarning("Müşteri imzası geçerli bir görsel formatında değil.");
        return null;
      }

      return bytes;
    }
    catch (FormatException ex)
    {
      _logger.LogWarning(ex, "Müşteri imzası base64 verisi çözümlenemedi.");
      return null;
    }
  }

  private byte[]? TryReadPhotoBytes(string? photoUrl)
  {
    try
    {
      if (string.IsNullOrWhiteSpace(photoUrl))
        return null;

      var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
      var rootFullPath = Path.GetFullPath(webRoot);

      var relative = photoUrl;
      if (Uri.TryCreate(photoUrl, UriKind.Absolute, out var uri) &&
          (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
      {
        relative = uri.AbsolutePath;
      }

      relative = relative.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
      var fullPath = Path.GetFullPath(Path.Combine(rootFullPath, relative));

      var rootWithSep = rootFullPath.EndsWith(Path.DirectorySeparatorChar)
          ? rootFullPath
          : rootFullPath + Path.DirectorySeparatorChar;

      if (!fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
      {
        _logger.LogWarning("Güvenli olmayan fotoğraf yolu engellendi: {Url}", photoUrl);
        return null;
      }

      if (File.Exists(fullPath))
        return File.ReadAllBytes(fullPath);

      _logger.LogWarning("Fotoğraf dosyada bulunamadı: {Path}", fullPath);
      return null;
    }
    catch (Exception ex)
    {
      _logger.LogWarning(ex, "Fotoğraf okunamadı: {Url}", photoUrl);
      return null;
    }
  }

  private static string ResolveFontFamily()
  {
    static IEnumerable<string> ReadNames(IEnumerable<object> fonts)
    {
      foreach (var font in fonts)
      {
        var prop = font.GetType().GetProperty("FamilyName") ?? font.GetType().GetProperty("Name");
        var value = prop?.GetValue(font)?.ToString();
        if (!string.IsNullOrWhiteSpace(value))
          yield return value;
      }
    }

    var available = ReadNames(FontManager.GetRegisteredFonts())
        .Concat(ReadNames(FontManager.GetSystemFonts()))
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    foreach (var candidate in new[] { "Lato", "Arial", "DejaVu Sans", "Liberation Sans" })
    {
      if (available.Contains(candidate))
        return candidate;
    }

    return available.FirstOrDefault() ?? "Lato";
  }

  private static bool LooksLikeImage(byte[] bytes)
  {
    if (bytes.Length < 4)
      return false;

    // PNG
    if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
      return true;

    // JPEG
    if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
      return true;

    // WEBP (RIFF....WEBP)
    if (bytes.Length >= 12 &&
        bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
        bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
      return true;

    return false;
  }

  private static string FormatDateTime(DateTimeOffset value)
      => value.ToLocalTime().ToString("dd.MM.yyyy HH:mm", TrCulture);

  private static string FormatTry(decimal amount)
      => $"{amount.ToString("N2", TrCulture)} ₺";

  private static string SeverityLabel(string? severity) => (severity ?? string.Empty).ToLowerInvariant() switch
  {
    "critical" => "Kritik",
    "major" => "Büyük",
    "minor" => "Küçük",
    "" => "-",
    _ => severity!
  };

  private static IContainer CellHeader(IContainer c) =>
      c.Background(Colors.Grey.Lighten3).Padding(3)
          .BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten1);

  private static IContainer CellBody(IContainer c, string bgColor) =>
      c.Background(bgColor).Padding(3).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2);

  private enum InspectionMode { Pickup, Return }
  private sealed record PreparedPhoto(string Label, byte[] Bytes);
}