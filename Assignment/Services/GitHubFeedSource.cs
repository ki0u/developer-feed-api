using System.Text.Json;
using Assignment.Models;

namespace Assignment.Services;

public sealed class GitHubFeedSource(IHttpClientFactory clientFactory) : IFeedSource
{
    public string Name => "github";

    public async Task<IReadOnlyList<AggregatedDataModel>> FetchAsync(CancellationToken cancellationToken)
    {
        using var client = clientFactory.CreateClient("GitHub");
        var cutoff = DateTime.UtcNow.AddDays(-30);
        var query = Uri.EscapeDataString(FormattableString.Invariant($"created:>={cutoff:yyyy-MM-dd}"));

        var response = await client.GetFromJsonAsync<GitHubSearchResponse>(
            $"search/repositories?q={query}&sort=stars&order=desc&per_page=100", cancellationToken);

        var repositories = response?.Items
            ?? throw new JsonException("GitHub returned no repository list.");

        return repositories.Select(repository => new AggregatedDataModel
        {
            Title = repository.FullName,
            Link = repository.HtmlUrl,
            CreationDate = repository.CreatedAt,
            Category = "repository",
            Source = Name
        }).ToArray();
    }
}
