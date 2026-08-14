using Azure.Data.Tables;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.Extensions.Logging;

namespace ABCRetail.OrderSystem.Services
{
    public class ProductService : IProductService
    {
        private readonly TableClient _tableClient;
        private readonly ILogger<ProductService> _logger;

        public ProductService(string connectionString, ILogger<ProductService> logger)
        {
            _logger = logger;
            var serviceClient = new TableServiceClient(connectionString);
            _tableClient = serviceClient.GetTableClient("Products");
            _tableClient.CreateIfNotExists();
        }

        public async Task AddProductAsync(Product product)
        {
            product.RowKey = Guid.NewGuid().ToString();
            product.PartitionKey = "Product";
            await _tableClient.AddEntityAsync(product);
        }

        public async Task<List<Product>> GetAllProductsAsync()
        {
            var list = new List<Product>();
            await foreach (var p in _tableClient.QueryAsync<Product>())
                list.Add(p);
            return list;
        }

        public async Task<List<Product>> GetProductsByCategoryAsync(string category)
        {
            var list = new List<Product>();
            await foreach (var p in _tableClient.QueryAsync<Product>(
                p => p.Category == category))
                list.Add(p);
            return list;
        }

        public async Task<Product?> GetProductAsync(string rowKey)
        {
            if (string.IsNullOrEmpty(rowKey)) return null;
            try
            {
                var r = await _tableClient.GetEntityAsync<Product>("Product", rowKey);
                return r.Value;
            }
            catch (Exception ex)
            {
                // Azure SDK can throw NullReferenceException (not just RequestFailedException)
                // when entity is not found in some SDK versions
                _logger?.LogWarning(ex, "GetProductAsync failed for rowKey: {RowKey}", rowKey);
                return null;
            }
        }

        public async Task UpdateProductAsync(Product product)
        {
            await _tableClient.UpdateEntityAsync(product, Azure.ETag.All, TableUpdateMode.Replace);
        }

        public async Task DeleteProductAsync(string rowKey)
        {
            await _tableClient.DeleteEntityAsync("Product", rowKey);
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            var all = await GetAllProductsAsync();
            return all.Select(p => p.Category)
                      .Distinct()
                      .OrderBy(c => c)
                      .ToList();
        }

        public async Task DecrementStockAsync(string rowKey, int quantity)
        {
            var product = await GetProductAsync(rowKey);
            if (product == null) return;
            product.StockQuantity = Math.Max(0, product.StockQuantity - quantity);
            await UpdateProductAsync(product);
        }
    }
}