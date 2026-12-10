using System.Diagnostics;
using System.Net;

namespace Assignment.Services;

public sealed class ProviderRequestHandler(string source, RequestStatistics statistics) : DelegatingHandler
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // retries a GET once. rate limits and Retry-After responses go straight back to the caller.
        if (request.Method == HttpMethod.Get)
        {
            try
            {
                var response = await SendAttemptAsync(request, cancellationToken);
                if (response.Headers.Contains("Retry-After") || !IsTransient(response.StatusCode))
                {
                    return response;
                }

                response.Dispose();
            }
            catch (HttpRequestException ex) when (ex.HttpRequestError is HttpRequestError.ConnectionError
                or HttpRequestError.NameResolutionError or HttpRequestError.ResponseEnded)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            await Task.Delay(RetryDelay, cancellationToken);
        }

        return await SendAttemptAsync(request, cancellationToken);
    }

    /// <summary>
    /// records each attempt up to the response headers or the point where it fails.
    /// </summary>
    private async Task<HttpResponseMessage> SendAttemptAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            statistics.Record(source, Stopwatch.GetElapsedTime(start));
        }
    }

    private static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.RequestTimeout or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;
}
