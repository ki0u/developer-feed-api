using System.Net;
using System.Text.Json;
using Assignment.Models;

namespace Assignment.Services;

public sealed class StackOverflowFeedSource(IHttpClientFactory clientFactory) : IFeedSource
{
    public string Name => "stack-overflow";

    public async Task<IReadOnlyList<AggregatedDataModel>> FetchAsync(CancellationToken cancellationToken)
    {
        using var client = clientFactory.CreateClient("StackOverflow");
        const string path = "questions?site=stackoverflow&tagged=c%23&sort=creation&order=desc&pagesize=10";

        var response = await client.GetFromJsonAsync<StackOverflowResponse>(path, cancellationToken);
        var questions = response?.Items
            ?? throw new JsonException("Stack Overflow returned no question list.");

        return questions.Select(question => new AggregatedDataModel
        {
            Title = WebUtility.HtmlDecode(question.Title),
            Link = question.Link,
            CreationDate = DateTimeOffset.FromUnixTimeSeconds(question.CreationDate),
            Category = "question",
            Source = Name
        }).ToArray();
    }
}
