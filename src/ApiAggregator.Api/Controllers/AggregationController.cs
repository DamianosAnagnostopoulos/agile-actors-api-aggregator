using ApiAggregator.Api.Models;
using ApiAggregator.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApiAggregator.Api.Controllers;

[ApiController]
[Route("api/aggregate")]
public class AggregationController : ControllerBase
{
    private readonly IAggregationService _aggregationService;

    public AggregationController(IAggregationService aggregationService)
    {
        _aggregationService = aggregationService;
    }

    [HttpGet]
    public async Task<ActionResult<AggregatedResponse>> Get(CancellationToken cancellationToken)
    {
        AggregatedResponse response = await _aggregationService.GetAggregatedDataAsync(cancellationToken);
        return Ok(response);
    }
}
