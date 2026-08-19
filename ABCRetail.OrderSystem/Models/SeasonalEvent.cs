using Azure;
using Azure.Data.Tables;
using System.ComponentModel.DataAnnotations;

namespace ABCRetail.OrderSystem.Models
{
    public class SeasonalEvent : ITableEntity
    {
        public string PartitionKey { get; set; } = "SeasonalEvent";
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        [Required(ErrorMessage = "Event title is required.")]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Slogan is required.")]
        [StringLength(200)]
        public string Slogan { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        // christmas | blackfriday | newyear | womensday | heritage | freedomday | default
        public string Theme { get; set; } = "default";

        public string BadgeText { get; set; } = "SALE";
        public int DiscountPercent { get; set; } = 0;

        public string ProductIdsCsv { get; set; } = string.Empty;
        [System.Text.Json.Serialization.JsonIgnore]
        public List<string> ProductIds => ProductIdsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        public DateTimeOffset StartDate { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset EndDate { get; set; } = DateTimeOffset.UtcNow.AddDays(7);
        public bool IsActive { get; set; } = true;

        // Computed — not stored in Azure
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsCurrentlyRunning =>
            IsActive &&
            DateTimeOffset.UtcNow >= StartDate &&
            DateTimeOffset.UtcNow <= EndDate;
    }
}