using System.ComponentModel.DataAnnotations;

namespace ABCRetail.OrderSystem.Models
{
    public class CheckoutViewModel
    {
        public string ProductId { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public double UnitPrice { get; set; }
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

        [Required(ErrorMessage = "Cardholder name is required.")]
        public string CardHolderName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Card number is required.")]
        [RegularExpression(@"^[\d\s]{13,19}$",
            ErrorMessage = "Enter a valid 13–16 digit card number.")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required.")]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$",
            ErrorMessage = "Format must be MM/YY")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV is required.")]
        [RegularExpression(@"^\d{3,4}$",
            ErrorMessage = "CVV must be 3 or 4 digits.")]
        public string CVV { get; set; } = string.Empty;

        public double TotalAmount => UnitPrice * Quantity;
    }
}