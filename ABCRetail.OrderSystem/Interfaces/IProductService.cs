using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IProductService
    {
        Task AddProductAsync(Product product);
        Task<List<Product>> GetAllProductsAsync();
        Task<List<Product>> GetProductsByCategoryAsync(string category);
        Task<Product?> GetProductAsync(string rowKey);
        Task UpdateProductAsync(Product product);
        Task DeleteProductAsync(string rowKey);
        Task<List<string>> GetCategoriesAsync();
        Task DecrementStockAsync(string rowKey, int quantity);
    }
}