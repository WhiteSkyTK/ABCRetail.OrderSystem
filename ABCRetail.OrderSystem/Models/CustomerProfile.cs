// Models/CustomerProfile.cs
using Azure;
using Azure.Data.Tables;
using System.ComponentModel.DataAnnotations;

namespace ABCRetail.OrderSystem.Models
{
    /// <summary>
    /// Represents a customer record stored in Azure Table Storage.
    /// Implements ITableEntity so the Azure SDK can serialise / deserialise it directly.
    /// </summary>
    public class CustomerProfile : ITableEntity
    {
        // ── ITableEntity required properties ─────────────────────────────────
        // These are managed by the controller/service, NOT the HTML form.
        public string PartitionKey { get; set; } = "RetailCustomer";
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        // ── Customer fields (validated on the server) ─────────────────────────
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(254, ErrorMessage = "Email cannot exceed 254 characters.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string PhoneNumber { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = "Customer";   // Customer or Admin

        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;
    }
}