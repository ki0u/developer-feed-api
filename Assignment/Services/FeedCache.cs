using System.Collections.Concurrent;
using Assignment.Models;
using Microsoft.Extensions.Caching.Memory;

namespace Assignment.Services;

public sealed class FeedCache(IMemoryCache cache, TimeProvider clock)
{
    private static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RetainFor = TimeSpan.FromMinutes(10);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> sourceLocks = new();

    /// <summary>
    /// returns the shared lock so only one request refreshes this source at a time.
    /// </summary>
    public SemaphoreSlim GetSourceLock(string source) =>
        sourceLocks.GetOrAdd(source, _ => new SemaphoreSlim(1));

    /// <summary>
    /// uses results under one minute old for normal requests and up to ten minutes old for fallback.
    /// </summary>
    public IReadOnlyList<AggregatedDataModel>? Get(string source, bool freshOnly)
    {
        if (!cache.TryGetValue(source, out CachedFeed? entry) || entry is null)
        {
            return null;
        }

        var age = clock.GetUtcNow() - entry.FetchedAt;
        var limit = freshOnly ? FreshFor : RetainFor;
        return age < limit ? entry.Items : null;
    }

    /// <summary>
    /// stores the latest successful result and records when it was fetched.
    /// </summary>
    public void Save(string source, IReadOnlyList<AggregatedDataModel> items) =>
        cache.Set(source, new CachedFeed(items, clock.GetUtcNow()), RetainFor);

    private sealed record CachedFeed(IReadOnlyList<AggregatedDataModel> Items, DateTimeOffset FetchedAt);
}
