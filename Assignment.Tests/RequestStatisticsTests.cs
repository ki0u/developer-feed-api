using System.Net;
using Assignment.Services;
using Xunit;

namespace Assignment.Tests;

public class RequestStatisticsTests
{
    [Fact]
    public void CountsConcurrentRequestsAndIncludesBucketBoundaries()
    {
        var statistics = new RequestStatistics();

        Parallel.For(0, 100, i => statistics.Record("github", TimeSpan.FromMilliseconds(
            new[] { 99, 100, 200, 201 }[i % 4])));

        var snapshot = statistics.GetSnapshot(["github", "stack-overflow"]);
        var github = snapshot[0];
        Assert.Equal(100, github.TotalRequests);
        Assert.Equal(150, github.AverageResponseTimeMs);
        Assert.Equal(new long[] { 25, 50, 25 }, github.Buckets.Select(bucket => bucket.RequestCount));
        Assert.Equal(new double?[] { 99, 150, 201 }, github.Buckets.Select(bucket => bucket.AverageResponseTimeMs));
        Assert.Equal(0, snapshot[1].TotalRequests);
        Assert.Null(snapshot[1].AverageResponseTimeMs);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, false, 2)]
    [InlineData(HttpStatusCode.ServiceUnavailable, true, 1)]
    [InlineData(HttpStatusCode.TooManyRequests, false, 1)]
    public async Task CountsEachAttemptAndOnlyRetriesAllowedResponses(
        HttpStatusCode status, bool hasRetryAfter, int expected)
    {
        var statistics = new RequestStatistics();
        using var client = new HttpClient(new ProviderRequestHandler("github", statistics)
        {
            InnerHandler = new FakeHttpHandler(status, hasRetryAfter)
        });

        using var response = await client.GetAsync("https://example.com/");

        Assert.Equal(expected == 2 ? HttpStatusCode.OK : status, response.StatusCode);
        Assert.Equal(expected, Assert.Single(statistics.GetSnapshot(["github"])).TotalRequests);
    }

    private sealed class FakeHttpHandler(HttpStatusCode firstStatus, bool hasRetryAfter) : HttpMessageHandler
    {
        private int attempts;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(++attempts == 1 ? firstStatus : HttpStatusCode.OK);
            if (hasRetryAfter)
            {
                response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
            }
            return Task.FromResult(response);
        }
    }
}
