using Application.Features.Inspections.Commands;
using Application.Features.Inspections.Queries;
using Application.Features.Rentals.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TS.Result;

namespace API.Controllers;

[ApiExplorerSettings(GroupName = "v1-Inspections")]
[Authorize]
public sealed class InspectionsController : BaseApiController
{
  /// Araç Teslim Alma Tutanağı (Check-out) oluşturur.
  [HttpPost("pickup")]
  public async Task<IActionResult> CreatePickup([FromBody] CreatePickupInspectionCommand command, CancellationToken token)
  {
    var result = await Mediator.Send(command, token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  /// Araç İade Alma Tutanağı (Check-in) oluşturur.
  [HttpPost("return")]
  public async Task<IActionResult> CreateReturn([FromBody] CreateReturnInspectionCommand command, CancellationToken token)
  {
    var result = await Mediator.Send(command, token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  /// Ekspertiz için dosya (fotoğraf/video) yükler.
  [HttpPost("upload")]
  [RequestSizeLimit(50 * 1024 * 1024)]
  public async Task<IActionResult> UploadFile(
                                        [FromForm] IFormFile file,
                                        [FromForm] string documentNumber,
                                        [FromForm] string vehicleInfo,
                                        [FromForm] bool isPickup,
                                        CancellationToken token)
  {
    if (file == null || file.Length == 0)
      return BadRequest(Result<string>.Failure("Dosya seçilmedi."));

    if (string.IsNullOrWhiteSpace(documentNumber))
      return BadRequest(Result<string>.Failure("Rezervasyon/Kiralama numarası zorunludur."));

    await using var stream = file.OpenReadStream();
    var command = new UploadInspectionFileCommand(
        stream, file.FileName, file.ContentType, file.Length,
        documentNumber, vehicleInfo, isPickup);

    var result = await Mediator.Send(command, token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  [HttpDelete("photo-delete/{id:guid}")]
  public async Task<IActionResult> DeletePhoto(Guid id, CancellationToken token)
  {
    var result = await Mediator.Send(new DeleteInspectionPhotoCommand(id), token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  // Geçici Dosya Silme Endpoint
  [HttpDelete("photo-temp-delete")]
  public async Task<IActionResult> DeleteTempFile([FromQuery] string url, CancellationToken token)
  {
    if (string.IsNullOrWhiteSpace(url))
      return BadRequest(Result<bool>.Failure("URL boş olamaz."));

    await Mediator.Send(new DeleteTempFileCommand(url), token);
    return Ok(Result<bool>.Succeed(true));
  }

  // ========== Rental Teslim-İade Tutanagı ===========

  // Rental teslim ekspertizi PDF tutanağını indirir
  [HttpGet("rental-pickup-pdf/{id:guid}")]
  public async Task<IActionResult> GetPickupPdf(Guid id, CancellationToken token)
  {
    var result = await Mediator.Send(new GetRentalInspectionPdfQuery(id, "pickup"), token);
    if (!result.IsSuccessful || result.Data is null)
      return BadRequest(result);

    return File(result.Data.PdfBytes, "application/pdf", result.Data.FileName);
  }

  // Rental iade ekspertizi PDF tutanağını indirir
  [HttpGet("rental-return-pdf/{id:guid}")]
  public async Task<IActionResult> GetRentalReturnPdf(Guid id, CancellationToken token)
  {
    var result = await Mediator.Send(new GetRentalInspectionPdfQuery(id, "return"), token);
    if (!result.IsSuccessful || result.Data is null)
      return BadRequest(result);

    return File(result.Data.PdfBytes, "application/pdf", result.Data.FileName);
  }

  // ========== Reservation Teslim-İade Tutanagı ===========

  // Reservation teslim ekspertizi PDF tutanağını indirir
  [HttpGet("reservation-pickup-pdf/{id:guid}")]
  public async Task<IActionResult> GetReservationPickupPdf(Guid id, CancellationToken token)
  {
    var result = await Mediator.Send(new GetReservationInspectionPdfQuery(id, "pickup"), token);
    if (!result.IsSuccessful || result.Data is null)
      return BadRequest(result);

    return File(result.Data.PdfBytes, "application/pdf", result.Data.FileName);
  }

  // Reservation iade ekspertizi PDF tutanağını indirir
  [HttpGet("reservation-return-pdf/{id:guid}")]
  public async Task<IActionResult> GetReservationReturnPdf(Guid id, CancellationToken token)
  {
    var result = await Mediator.Send(new GetReservationInspectionPdfQuery(id, "return"), token);
    if (!result.IsSuccessful || result.Data is null)
      return BadRequest(result);

    return File(result.Data.PdfBytes, "application/pdf", result.Data.FileName);
  }
}