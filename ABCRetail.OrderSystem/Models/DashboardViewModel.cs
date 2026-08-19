// Models/DashboardViewModel.cs
namespace ABCRetail.OrderSystem.Models
{
    /// <summary>
    /// Carries real-time counts and recent records from all four Azure
    /// storage services to the Dashboard view.
    /// </summary>
    public class DashboardViewModel
    {
        // --- Counts (shown in stat cards) ---
        public int CustomerCount { get; set; }
        public int ImageCount { get; set; }
        public int QueueMessageCount { get; set; }
        public int LogFileCount { get; set; }

        // --- Recent records (shown in preview tables / lists) ---
        public List<CustomerProfile> RecentCustomers { get; set; } = new();
        public List<ProductImage> RecentImages { get; set; } = new();
        public List<string> RecentMessages { get; set; } = new();
        public List<string> RecentLogs { get; set; } = new();

        // --- Error flags (so the view can show a warning instead of crashing) ---
        public bool CustomerError { get; set; }
        public bool ImageError { get; set; }
        public bool QueueError { get; set; }
        public bool LogError { get; set; }

        public List<SeasonalEvent> ActiveEvents { get; set; } = new();
    }
}