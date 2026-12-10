using System.Text.Json;
using Assignment.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment.Controllers;

[ApiController]
[Route("api/github")]
public class GitHubController(GitHubFeedSource source) : ControllerBase
{
    [HttpGet("top")]
    public async Task<IActionResult> GetTop(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await source.FetchAsync(cancellationToken));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return Problem(statusCode: 502, title: "Could not read the GitHub response.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Problem(statusCode: 504, title: "The GitHub request timed out.");
        }
    }
}
