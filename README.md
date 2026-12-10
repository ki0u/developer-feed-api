# Developer feed API

ASP.NET Core API that combines GitHub repositories, Stack Overflow questions, and DEV articles. All three upstream APIs use public endpoints. No API keys are needed.

## Run locally

Install the .NET 8 SDK. Open the solution in Visual Studio and launch the HTTPS profile, or run these commands from the solution folder:

```powershell
dotnet restore
dotnet run --project Assignment --launch-profile https
```

Open [Swagger UI](https://localhost:7063/swagger). If the local HTTPS certificate is untrusted, run `dotnet dev-certs https --trust` and restart the app.

Run the unit tests with `dotnet test`. They use fake providers and HTTP responses.

## Aggregate endpoint

`GET /api/aggregate?category=article&sort=oldest`

- `category` is optional and accepts `repository`, `question`, or `article`.
- `sort` accepts `newest` (default) or `oldest`. An unsupported sort returns 400.
- Filtering and sorting apply to the combined results. GitHub selects up to 100 repositories created in the last 30 days by total stars. Stack Overflow fetches 10 recent C# questions, and DEV fetches up to 10 published articles.

Example response:

```json
{
  "items": [
    {
      "title": "Example article",
      "link": "https://dev.to/example/example-article",
      "source": "dev-to",
      "category": "article",
      "creationDate": "2026-12-01T10:00:00+00:00"
    }
  ],
  "sources": {
    "github": "cached",
    "stack-overflow": "unavailable",
    "dev-to": "available"
  }
}
```

The aggregator starts provider calls concurrently. An `available` source supplied a live result. A `cached` source supplied a result less than one minute old. A `stale` source supplied its last successful result after a refresh failed, up to ten minutes from the original fetch. An `unavailable` source contributed no data. If every source is unavailable, the endpoint returns 503 with the same response shape.

The HTTP clients retry one GET after 250 ms on selected temporary HTTP and connection failures. Rate-limit responses and responses with `Retry-After` pass through to fallback. The per-provider client timeouts cover both attempts together.

## Statistics endpoint

`GET /api/statistics` returns one row per provider with `source`, `totalRequests`, `averageResponseTimeMs`, and `buckets`. Each bucket contains `name`, `requestCount`, and `averageResponseTimeMs`.

| Bucket | Time |
| --- | --- |
| fast | Under 100 ms |
| average | 100 to 200 ms, inclusive |
| slow | Over 200 ms |

Each outbound attempt counts, including failed attempts and retries. Timing runs until the response headers arrive or the attempt throws. Cache hits make no outbound request. A bucket with no attempts has a null average. Statistics and cache data are in memory for the lifetime of the running app.

The individual provider routes in Swagger are useful for checking integrations directly. They make live calls and share the same request statistics and retry behavior.

## Adding a provider

Implement `IFeedSource` to fetch and map the external response to `AggregatedDataModel`, then register it with a named HTTP client and request handler in `Program.cs`. The aggregate endpoint picks up the registered source automatically.
