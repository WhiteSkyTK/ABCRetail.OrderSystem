namespace ABCRetail.OrderSystem.Models
{
    public class CartItem
    {
        public string ProductId { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string ImageName { get; set; } = string.Empty;
        public double UnitPrice { get; set; }
        public int Quantity { get; set; } = 1;
        public double Total => UnitPrice * Quantity;
    }
}