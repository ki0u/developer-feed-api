using System.Text.Json;
using Assignment.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment.Controllers;

[ApiController]
[Route("api/stackoverflow")]
public class StackOverflowController(StackOverflowFeedSource source) : ControllerBase
{
    [HttpGet("questions")]
    public async Task<IActionResult> GetQuestions(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await source.FetchAsync(cancellationToken));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return Problem(statusCode: 502, title: "Could not read the Stack Overflow response.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Problem(statusCode: 504, title: "The Stack Overflow request timed out.");
        }
    }
}
