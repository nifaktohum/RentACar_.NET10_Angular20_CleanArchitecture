using Application.Features.Dashboard.Queries;
using Application.Specifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiExplorerSettings(GroupName = "v1-Dashboards")]
[Authorize]
public sealed class DashboardController : BaseApiController
{
  [HttpGet("summary")]
  public async Task<IActionResult> GetSummary(CancellationToken token)
  {
    var result = await Mediator.Send(new GetDashboardStatsQuery(), token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  [HttpGet("recent-reservations")]
  public async Task<IActionResult> GetRecentReservations([FromQuery] DashboardSpecParams specParams, CancellationToken token = default)
  {
    var result = await Mediator.Send(new GetRecentReservationsQuery(specParams), token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  [HttpGet("upcoming-returns")]
  public async Task<IActionResult> GetUpcomingReturns([FromQuery] DashboardSpecParams specParams, CancellationToken token = default)
  {
    var result = await Mediator.Send(new GetUpcomingReturnsQuery(specParams), token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }

  [HttpGet("vehicle-status-distribution")]
  public async Task<IActionResult> GetVehicleStatusDistribution( [FromQuery] DashboardSpecParams specParams, CancellationToken token = default)
  {
    var result = await Mediator.Send(new GetVehicleStatusDistributionQuery(specParams), token);
    return result.IsSuccessful ? Ok(result) : BadRequest(result);
  }
}