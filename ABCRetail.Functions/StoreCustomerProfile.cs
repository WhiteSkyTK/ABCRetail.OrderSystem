using System.Net;
using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace ABCRetail.Functions
{
    public class StoreCustomerProfile
    {
        private readonly ILogger _logger;
        public StoreCustomerProfile(ILoggerFactory loggerFactory)
            => _logger = loggerFactory.CreateLogger<StoreCustomerProfile>();

        [Function("StoreCustomerProfile")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            _logger.LogInformation("[Background] StoreCustomerProfile triggered.");

            string body = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<CustomerEntity>(body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (customer == null)
                return req.CreateResponse(HttpStatusCode.BadRequest);

            string cs = Environment.GetEnvironmentVariable("AzureWebJobsStorage")!;
            var tableClient = new TableClient(cs, "CustomerProfiles");
            await tableClient.CreateIfNotExistsAsync();

            customer.RowKey = Guid.NewGuid().ToString();
            customer.PartitionKey = "RetailCustomer";
            await tableClient.AddEntityAsync(customer);

            _logger.LogInformation("[Background] Customer {Name} stored in Azure Tables.", customer.FirstName);
            return req.CreateResponse(HttpStatusCode.OK);
        }
    }

    public class CustomerEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = "RetailCustomer";
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }
}