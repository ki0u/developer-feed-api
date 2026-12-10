using Assignment.Controllers;
using Assignment.Models;
using Assignment.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Assignment.Tests;

public class AggregationTests
{
    [Fact]
    public async Task FetchesTogetherAndSortsFilteredItemsAcrossSources()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var allStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = 0;

        FakeSource Source(string name, string category, int day) => new(name, async token =>
        {
            if (Interlocked.Increment(ref started) == 3)
            {
                allStarted.SetResult();
            }
            await allStarted.Task.WaitAsync(token);
            return [Item(name, category, day)];
        });

        var aggregator = Create(cache, TimeProvider.System, Source("first", "article", 3),
            Source("second", "article", 1), Source("third", "question", 2));
        var result = await aggregator.GetAsync("ARTICLE", true, timeout.Token);

        Assert.Equal(new[] { "second", "first" }, result.Items.Select(item => item.Source));
        Assert.All(result.Sources.Values, status => Assert.Equal("available", status));
    }

    [Fact]
    public async Task UsesFreshCacheThenFallsBackUntilItExpires()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new TestClock();
        var calls = 0;
        var source = new FakeSource("github", _ =>
        {
            if (++calls > 1)
            {
                throw new HttpRequestException("Simulated outage");
            }
            return Task.FromResult<IReadOnlyList<AggregatedDataModel>>([Item("github", "repository", 1)]);
        });
        var aggregator = Create(cache, clock, source);
        var controller = new AggregateController(aggregator);

        await aggregator.GetAsync(null, false, default);
        var fresh = await aggregator.GetAsync(null, false, default);
        Assert.Equal("cached", fresh.Sources["github"]);
        Assert.Equal(1, calls);

        clock.Now += TimeSpan.FromMinutes(2);
        var fallback = Assert.IsType<OkObjectResult>((await controller.Get(default)).Result);
        var result = Assert.IsType<AggregatedDataResponse>(fallback.Value);
        Assert.Equal("stale", result.Sources["github"]);
        Assert.Single(result.Items);

        clock.Now += TimeSpan.FromMinutes(8);
        var unavailable = Assert.IsType<ObjectResult>((await controller.Get(default)).Result);
        Assert.Equal(503, unavailable.StatusCode);
    }

    [Fact]
    public async Task KeepsAvailableItemsWhenAnotherProviderFails()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var aggregator = Create(cache, TimeProvider.System,
            new FakeSource("github", _ => throw new HttpRequestException("Simulated outage")),
            new FakeSource("dev-to", _ => Task.FromResult<IReadOnlyList<AggregatedDataModel>>(
                [Item("dev-to", "article", 1)])));

        var result = await aggregator.GetAsync(null, false, default);

        Assert.Equal("unavailable", result.Sources["github"]);
        Assert.Equal("dev-to", Assert.Single(result.Items).Source);
    }

    private static FeedAggregator Create(MemoryCache cache, TimeProvider clock, params FakeSource[] sources) =>
        new(sources, new FeedCache(cache, clock), NullLogger<FeedAggregator>.Instance);

    private static AggregatedDataModel Item(string source, string category, int day) => new()
    {
        Title = source,
        Link = "https://example.com/",
        Source = source,
        Category = category,
        CreationDate = new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.Zero)
    };

    private sealed record FakeSource(
        string Name, Func<CancellationToken, Task<IReadOnlyList<AggregatedDataModel>>> Fetch) : IFeedSource
    {
        public Task<IReadOnlyList<AggregatedDataModel>> FetchAsync(CancellationToken token) => Fetch(token);
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
