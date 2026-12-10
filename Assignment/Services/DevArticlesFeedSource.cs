using System.Text.Json;
using Assignment.Models;

namespace Assignment.Services;

public sealed class DevArticlesFeedSource(IHttpClientFactory clientFactory) : IFeedSource
{
    public string Name => "dev-to";

    public async Task<IReadOnlyList<AggregatedDataModel>> FetchAsync(CancellationToken cancellationToken)
    {
        using var client = clientFactory.CreateClient("DevTo");

        var articles = await client.GetFromJsonAsync<List<DevArticleModel>>(
            "articles?per_page=10", cancellationToken)
            ?? throw new JsonException("DEV returned no article list.");

        return articles.Select(article => new AggregatedDataModel
        {
            Title = article.Title,
            Link = article.Url,
            CreationDate = article.PublishedAt,
            Category = "article",
            Source = Name
        }).ToArray();
    }
}
