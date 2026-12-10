using System.Text.Json;
using Assignment.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment.Controllers;

[ApiController]
[Route("api/devto")]
public class DevArticlesController(DevArticlesFeedSource source) : ControllerBase
{
    [HttpGet("articles")]
    public async Task<IActionResult> GetArticles(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await source.FetchAsync(cancellationToken));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return Problem(statusCode: 502, title: "Could not read the DEV response.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Problem(statusCode: 504, title: "The DEV request timed out.");
        }
    }
}
