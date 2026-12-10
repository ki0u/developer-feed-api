namespace Assignment.Models;

public sealed record ApiStatistics(
    string Source, long TotalRequests, double? AverageResponseTimeMs, IReadOnlyList<LatencyBucket> Buckets);

public sealed record LatencyBucket(string Name, long RequestCount, double? AverageResponseTimeMs);
