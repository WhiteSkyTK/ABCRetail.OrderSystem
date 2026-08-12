using System.ComponentModel.DataAnnotations;

namespace ABCRetail.OrderSystem.Models
{
    public class CheckoutViewModel
    {
        public string ProductId { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public string ImageSasUrl { get; set; } = string.Empty;

        [Range(1, 99, ErrorMessage = "Quantity must be between 1 and 99.")]
        public int Quantity { get; set; } = 1;

        [Required(ErrorMessage = "Full name is required.")]
        public string CustomerName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required, Phone]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Delivery address is required.")]
        public string Address { get; set; } = string.Empty;

        public decimal TotalAmount => UnitPrice * Quantity;
    }
}