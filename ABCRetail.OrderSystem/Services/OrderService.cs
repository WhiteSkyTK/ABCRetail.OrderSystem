using Azure.Data.Tables;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Services
{
    public class OrderService : IOrderService
    {
        private readonly TableClient _tableClient;

        public OrderService(string connectionString)
        {
            var serviceClient = new TableServiceClient(connectionString);
            _tableClient = serviceClient.GetTableClient("Orders");
            _tableClient.CreateIfNotExists();
        }

        public async Task PlaceOrderAsync(Order order)
        {
            order.RowKey = Guid.NewGuid().ToString();
            order.OrderId = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{order.RowKey[..6].ToUpper()}";
            order.PartitionKey = "Order";
            order.Status = "Pending";
            await _tableClient.AddEntityAsync(order);
        }

        public async Task<List<Order>> GetAllOrdersAsync()
        {
            var list = new List<Order>();
            await foreach (var o in _tableClient.QueryAsync<Order>())
                list.Add(o);
            return list.OrderByDescending(o => o.Timestamp).ToList();
        }

        public async Task<List<Order>> GetOrdersByEmailAsync(string email)
        {
            var list = new List<Order>();
            await foreach (var o in _tableClient.QueryAsync<Order>(o => o.CustomerEmail == email))
                list.Add(o);
            return list.OrderByDescending(o => o.Timestamp).ToList();
        }

        public async Task<Order?> GetOrderAsync(string rowKey)
        {
            if (string.IsNullOrEmpty(rowKey)) return null;
            try
            {
                var r = await _tableClient.GetEntityAsync<Order>("Order", rowKey);
                return r.Value;
            }
            catch { return null; }
        }

        public async Task UpdateOrderStatusAsync(string rowKey, string status, string? cancellationReason = null)
        {
            var order = await GetOrderAsync(rowKey);
            if (order == null) return;
            order.Status = status;
            if (cancellationReason != null)
                order.CancellationReason = cancellationReason;
            await _tableClient.UpdateEntityAsync(order, Azure.ETag.All, TableUpdateMode.Replace);
        }

        public async Task UpdateOrderContactAsync(string rowKey, string phone, string address)
        {
            var order = await GetOrderAsync(rowKey);
            if (order == null) return;
            order.CustomerPhone = phone;
            order.Address = address;
            await _tableClient.UpdateEntityAsync(order, Azure.ETag.All, TableUpdateMode.Replace);
        }

        public async Task DeleteOrderAsync(string rowKey)
            => await _tableClient.DeleteEntityAsync("Order", rowKey);
    }
}