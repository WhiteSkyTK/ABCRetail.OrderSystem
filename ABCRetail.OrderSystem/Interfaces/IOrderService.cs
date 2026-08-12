using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IOrderService
    {
        Task PlaceOrderAsync(Order order);
        Task<List<Order>> GetAllOrdersAsync();
        Task<List<Order>> GetOrdersByEmailAsync(string email);
        Task UpdateOrderStatusAsync(string rowKey, string status);
    }
}