using ApiAggregator.Api.Models;
using ApiAggregator.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiAggregator.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stats")]
public class StatsController : ControllerBase
{
    private readonly IStatisticsService _statisticsService;

    public StatsController(IStatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    [HttpGet]
    public ActionResult<List<ApiStatistics>> Get()
    {
        List<ApiStatistics> statistics = _statisticsService.GetStatistics();
        return Ok(statistics);
    }
}
