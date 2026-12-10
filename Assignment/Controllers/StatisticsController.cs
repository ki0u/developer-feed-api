using Assignment.Models;
using Assignment.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment.Controllers;

[ApiController]
[Route("api/statistics")]
public sealed class StatisticsController(RequestStatistics statistics, IEnumerable<IFeedSource> sources) : ControllerBase
{
    /// <summary>
    /// returns request counts and average response times for each provider.
    /// </summary>
    [HttpGet]
    public IReadOnlyList<ApiStatistics> Get() => statistics.GetSnapshot(sources.Select(source => source.Name));
}
