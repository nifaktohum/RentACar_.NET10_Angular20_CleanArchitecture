using Application.Features.Rentals.Commands;
using Application.Features.Rentals.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TS.Result;

namespace API.Controllers;

[ApiExplorerSettings(GroupName = "v1-Rentals")]
[Authorize]
public sealed class RentalsController : BaseApiController
{
  [HttpPost("create")]
  public async Task<IActionResult> Create([FromBody] CreateRentalCommand command, CancellationToken token)
  {
    var result = await Mediator.Send(command, token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }
  
  [HttpPost("complete/{id:guid}")]
  public async Task<IActionResult> Complete(Guid id, [FromBody] CompleteRentalCommand command, CancellationToken token)
  {
    if (id != command.RentalId)
      return BadRequest(Result<bool>.Failure("URL'deki ID ile body'deki ID eşleşmiyor!"));

    var result = await Mediator.Send(command, token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  [HttpPost("cancel/{id:guid}")]
  public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelRentalCommand command, CancellationToken token)
  {
    if (id != command.RentalId)
      return BadRequest(Result<bool>.Failure("URL'deki ID ile body'deki ID eşleşmiyor!"));

    var result = await Mediator.Send(command, token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  // ==================== QUERIES ====================

  [HttpGet("get-by-id/{id:guid}")]
  public async Task<IActionResult> GetById(Guid id, CancellationToken token)
  {
    var result = await Mediator.Send(new GetRentalByIdQuery(id), token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  

  [HttpGet("get-all")]
  public async Task<IActionResult> GetAll([FromQuery] GetAllRentalQuery query, CancellationToken token)
  {
    var result = await Mediator.Send(query, token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }
}
