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
            await foreach (var o in _tableClient.QueryAsync<Order>(
                o => o.CustomerEmail == email))
                list.Add(o);
            return list;
        }

        public async Task UpdateOrderStatusAsync(string rowKey, string status)
        {
            var order = await _tableClient.GetEntityAsync<Order>("Order", rowKey);
            order.Value.Status = status;
            await _tableClient.UpdateEntityAsync(order.Value, Azure.ETag.All, TableUpdateMode.Replace);
        }
    }
}