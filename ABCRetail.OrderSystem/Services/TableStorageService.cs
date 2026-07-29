// Services/TableStorageService.cs
using Azure.Data.Tables;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Services
{
    public class TableStorageService : ITableStorageService
    {
        private readonly TableClient _tableClient;

        public TableStorageService(string connectionString)
        {
            // Initialize the client and ensure the table exists
            var serviceClient = new TableServiceClient(connectionString);
            _tableClient = serviceClient.GetTableClient("CustomerProfiles");
            _tableClient.CreateIfNotExists();
        }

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
            var queryResults = _tableClient.QueryAsync<CustomerProfile>();

            await foreach (var customer in queryResults)
            {
                customers.Add(customer);
            }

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
            // ETag.All = update regardless of concurrent edits (fine for this project)
            await _tableClient.UpdateEntityAsync(customer, Azure.ETag.All, TableUpdateMode.Replace);
        }
    }
}