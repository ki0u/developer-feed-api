using System.Text.Json.Serialization;

namespace Assignment.Models
{
    public class StackOverflowDataModel
    {
        [JsonPropertyName("title")]
        public required string Title { get; set; }

        [JsonPropertyName("link")]
        public required string Link { get; set; }

        [JsonPropertyName("creation_date")]
        public required long CreationDate { get; set; }
    }

    public class StackOverflowResponse
    {
        [JsonPropertyName("items")]
        public required List<StackOverflowDataModel> Items { get; set; }
    }
}
