using Application.Features.Inspections.Commands;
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
}