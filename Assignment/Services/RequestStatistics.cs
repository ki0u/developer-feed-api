using Assignment.Models;

namespace Assignment.Services;

public sealed class RequestStatistics
{
    private static readonly string[] BucketNames = ["fast", "average", "slow"];
    private readonly object sync = new();
    private readonly Dictionary<string, BucketTotals[]> sources = new();

    public void Record(string source, TimeSpan duration)
    {
        var milliseconds = duration.TotalMilliseconds;
        var index = milliseconds < 100 ? 0 : milliseconds <= 200 ? 1 : 2;

        lock (sync)
        {
            if (!sources.TryGetValue(source, out var buckets))
            {
                buckets = new BucketTotals[BucketNames.Length];
                sources.Add(source, buckets);
            }

            buckets[index].Count++;
            buckets[index].Milliseconds += milliseconds;
        }
    }

    /// <summary>
    /// reads counts and timings together so requests cannot change them during the snapshot.
    /// </summary>
    public IReadOnlyList<ApiStatistics> GetSnapshot(IEnumerable<string> names)
    {
        lock (sync)
        {
            return names.OrderBy(name => name, StringComparer.Ordinal).Select(name =>
            {
                var totals = sources.GetValueOrDefault(name) ?? new BucketTotals[BucketNames.Length];
                var count = totals.Sum(bucket => bucket.Count);
                return new ApiStatistics(name, count,
                    Average(totals.Sum(bucket => bucket.Milliseconds), count),
                    totals.Select((bucket, index) => new LatencyBucket(
                        BucketNames[index], bucket.Count, Average(bucket.Milliseconds, bucket.Count))).ToArray());
            }).ToArray();
        }
    }

    private static double? Average(double sum, long count) => count == 0 ? null : Math.Round(sum / count, 2);

    private struct BucketTotals
    {
        public long Count;
        public double Milliseconds;
    }
}
