using System.Text.Json;
using Assignment.Models;

namespace Assignment.Services;

public sealed class FeedAggregator(IEnumerable<IFeedSource> sources,FeedCache cache,ILogger<FeedAggregator> logger)
{
    /// <summary>
    /// gets data from all providers before applying the filter and date order.
    /// </summary>
    public async Task<AggregatedDataResponse> GetAsync(string? category, bool oldestFirst, CancellationToken cancellationToken)
    {
        var results = await Task.WhenAll(sources.Select(source => FetchAsync(source, cancellationToken)));

        var items = results.SelectMany(result => result.Items);
        if (!string.IsNullOrWhiteSpace(category))
        {
            items = items.Where(item => item.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        var sorted = oldestFirst
            ? items.OrderBy(item => item.CreationDate)
            : items.OrderByDescending(item => item.CreationDate);

        return new AggregatedDataResponse(
            sorted.ToArray(),
            results.ToDictionary(
                result => result.Source, result => result.Status));
    }

    private async Task<SourceResult> FetchAsync(IFeedSource source, CancellationToken cancellationToken)
    {
        // lets concurrent callers share the refresh for this provider.
        var sourceLock = cache.GetSourceLock(source.Name);
        await sourceLock.WaitAsync(cancellationToken);
        try
        {
            var cached = cache.Get(source.Name, freshOnly: true);
            if (cached is not null)
            {
                return new SourceResult(source.Name, "cached", cached);
            }

            var items = await source.FetchAsync(cancellationToken);
            cache.Save(source.Name, items);
            return new SourceResult(source.Name, "available", items);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is HttpRequestException or JsonException or IOException or OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not fetch feed from {Source}.", source.Name);
            var fallback = cache.Get(source.Name, freshOnly: false);
            return fallback is null
                ? new SourceResult(source.Name, "unavailable", [])
                : new SourceResult(source.Name, "stale", fallback);
        }
        finally
        {
            sourceLock.Release();
        }
    }

    private sealed record SourceResult(string Source, string Status, IReadOnlyList<AggregatedDataModel> Items);
}
