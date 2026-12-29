using Application.Common.Models;

namespace Application.Services;

public interface IInspectionPdfService
{
  byte[] GeneratePickupPdf(InspectionPdfModel model);
  byte[] GenerateReturnPdf(InspectionPdfModel model);
}
