// Interfaces/ITableStorageService.cs
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Interfaces
{
    public interface ITableStorageService
    {
        Task AddCustomerAsync(CustomerProfile customer);
        Task<List<CustomerProfile>> GetAllCustomersAsync();
        Task DeleteCustomerAsync(string partitionKey, string rowKey);
    }
}