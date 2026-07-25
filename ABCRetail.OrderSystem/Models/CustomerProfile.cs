// Models/CustomerProfile.cs
using Azure;
using Azure.Data.Tables;

namespace ABCRetail.OrderSystem.Models
{
    public class CustomerProfile : ITableEntity
    {
        // Required by ITableEntity
        public string PartitionKey { get; set; } = "RetailCustomer";
        public string RowKey { get; set; } // We will use this for the Customer ID
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        // Custom Properties
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
    }
}