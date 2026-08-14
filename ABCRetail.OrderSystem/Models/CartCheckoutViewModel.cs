using System.ComponentModel.DataAnnotations;

namespace ABCRetail.OrderSystem.Models
{
    public class CartCheckoutViewModel
    {
        public List<CartItem> Items { get; set; } = new();

        [Required(ErrorMessage = "Full name is required.")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required."), EmailAddress]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required."), Phone]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Delivery address is required.")]
        public string Address { get; set; } = string.Empty;

        // ── Simulated payment fields ──────────────────────────────────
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

        public decimal Total => Items.Sum(i => i.Total);
    }
}