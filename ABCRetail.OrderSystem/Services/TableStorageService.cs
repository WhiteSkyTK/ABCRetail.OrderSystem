using Azure.Data.Tables;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.Extensions.Logging;

namespace ABCRetail.OrderSystem.Services
{
    public class TableStorageService : ITableStorageService
    {
        private readonly TableClient _tableClient;
        private readonly ILogger<TableStorageService> _logger;

        public TableStorageService(string connectionString, ILogger<TableStorageService> logger)
        {
            _logger = logger;
            var serviceClient = new TableServiceClient(connectionString);
            _tableClient = serviceClient.GetTableClient("CustomerProfiles");
            _tableClient.CreateIfNotExists();
        }

        // Writes directly to Azure Table Storage — no function call here
        public async Task AddCustomerAsync(CustomerProfile customer)
        {
            await _tableClient.AddEntityAsync(customer);
        }

        public async Task DeleteCustomerAsync(string partitionKey, string rowKey)
        {
            await _tableClient.DeleteEntityAsync(partitionKey, rowKey);
        }

        public async Task<List<CustomerProfile>> GetAllCustomersAsync()
        {
            var customers = new List<CustomerProfile>();
            await foreach (var customer in _tableClient.QueryAsync<CustomerProfile>())
                customers.Add(customer);
            return customers;
        }

        public async Task<CustomerProfile?> GetCustomerAsync(string partitionKey, string rowKey)
        {
            try
            {
                var response = await _tableClient.GetEntityAsync<CustomerProfile>(partitionKey, rowKey);
                return response.Value;
            }
            catch (Azure.RequestFailedException)
            {
                return null;
            }
        }

        public async Task UpdateCustomerAsync(CustomerProfile customer)
        {
            await _tableClient.UpdateEntityAsync(customer, Azure.ETag.All, TableUpdateMode.Replace);
        }


        public async Task<CustomerProfile?> GetCustomerByEmailAsync(string email)
        {
            if (string.IsNullOrEmpty(email)) return null;
            try
            {
                await foreach (var c in _tableClient.QueryAsync<CustomerProfile>(
                    c => c.Email == email))
                    return c;
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying customer by email {Email}.", email);
                return null;
            }
        }
    }
}