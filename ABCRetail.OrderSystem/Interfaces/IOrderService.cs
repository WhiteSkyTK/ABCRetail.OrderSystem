using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IOrderService
    {
        Task PlaceOrderAsync(Order order);
        Task<List<Order>> GetAllOrdersAsync();
        Task<List<Order>> GetOrdersByEmailAsync(string email);
        Task<Order?> GetOrderAsync(string rowKey);
        Task UpdateOrderStatusAsync(string rowKey, string status, string? cancellationReason = null);
        Task DeleteOrderAsync(string rowKey);
        Task UpdateOrderContactAsync(string rowKey, string phone, string address);
    }
}