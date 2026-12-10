namespace Assignment.Models;

public sealed record AggregatedDataResponse(
    IReadOnlyList<AggregatedDataModel> Items,
    IReadOnlyDictionary<string, string> Sources);
