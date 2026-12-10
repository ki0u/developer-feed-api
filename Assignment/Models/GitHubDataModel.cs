using System.Text.Json.Serialization;


namespace Assignment.Models


{
    public class GitHubDataModel
    {
        [JsonPropertyName("full_name")]
        public required string FullName { get; set; }

        [JsonPropertyName("html_url")]
        public required string HtmlUrl { get; set; }

        [JsonPropertyName("created_at")]
        public required DateTimeOffset CreatedAt { get; set; }

        [JsonPropertyName("stargazers_count")]
        public int StargazersCount { get; set; }
    }

    public class GitHubSearchResponse
    {
        [JsonPropertyName("items")]
        public required List<GitHubDataModel> Items { get; set; }
    }
}
