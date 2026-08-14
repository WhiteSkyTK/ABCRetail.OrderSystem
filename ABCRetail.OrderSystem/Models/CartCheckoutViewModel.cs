using System.ComponentModel.DataAnnotations;

namespace ABCRetail.OrderSystem.Models
{
    public class CartCheckoutViewModel
    {
        public List<CartItem> Items { get; set; } = new();

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required, Phone]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required]
        public string Address { get; set; } = string.Empty;

        public decimal Total => Items.Sum(i => i.Total);
    }
}