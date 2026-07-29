namespace ABCRetail.OrderSystem.Models
{
    public class ProductImage
    {
        public string Name { get; set; } = string.Empty;  // blob filename e.g. xbox.jpg
        public string SasUrl { get; set; } = string.Empty;  // signed URL for display
    }
}