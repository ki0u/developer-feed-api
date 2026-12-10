using System.Text.Json.Serialization;

namespace Assignment.Models;

public class DevArticleModel
{
    public required string Title { get; set; }
    public required string Url { get; set; }

    [JsonPropertyName("published_at")]
    public required DateTimeOffset PublishedAt { get; set; }
}
