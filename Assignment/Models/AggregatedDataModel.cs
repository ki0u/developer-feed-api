namespace Assignment.Models
{
    public class AggregatedDataModel
    {
        public required string Title { get; set; }
        public required string Link { get; set; }
        public required string Source { get; set; }
        public required string Category { get; set; }
        public DateTimeOffset CreationDate { get; set; }

    }
}
