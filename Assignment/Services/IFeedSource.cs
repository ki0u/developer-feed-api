using Assignment.Models;

namespace Assignment.Services;

/// <summary>
/// gives each provider the same way to return items to the aggregator.
/// </summary>
public interface IFeedSource
{
    string Name { get; }

    Task<IReadOnlyList<AggregatedDataModel>> FetchAsync(CancellationToken cancellationToken);
}
