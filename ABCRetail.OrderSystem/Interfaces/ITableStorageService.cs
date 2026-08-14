// Interfaces/ITableStorageService.cs
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Interfaces
{
    public interface ITableStorageService
    {
        Task AddCustomerAsync(CustomerProfile customer);
        Task<List<CustomerProfile>> GetAllCustomersAsync();
        Task DeleteCustomerAsync(string partitionKey, string rowKey);
        Task<CustomerProfile?> GetCustomerAsync(string partitionKey, string rowKey);
        Task UpdateCustomerAsync(CustomerProfile customer);
        Task<CustomerProfile?> GetCustomerByEmailAsync(string email);
    }
}