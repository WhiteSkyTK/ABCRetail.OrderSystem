using System.Net;
using System.Text;
using System.Text.Json;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace ABCRetail.Functions
{
    public class ProcessOrderTransaction
    {
        private readonly ILogger _logger;
        public ProcessOrderTransaction(ILoggerFactory loggerFactory)
            => _logger = loggerFactory.CreateLogger<ProcessOrderTransaction>();

        [Function("ProcessOrderTransaction")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            _logger.LogInformation("[Background] ProcessOrderTransaction triggered.");

            string body = await new StreamReader(req.Body).ReadToEndAsync();
            var order = JsonSerializer.Deserialize<OrderMessageModel>(body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (order == null)
                return req.CreateResponse(HttpStatusCode.BadRequest);

            string cs = Environment.GetEnvironmentVariable("AzureWebJobsStorage")!;
            var queueClient = new QueueClient(cs, "order-processing");
            await queueClient.CreateIfNotExistsAsync();

            string raw = $"Order #{order.OrderId} | Customer: {order.CustomerEmail} | " +
                         $"Total: R{order.TotalAmount:F2} | Status: {order.Status} | " +
                         $"Timestamp: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss UTC}";

            string base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
            await queueClient.SendMessageAsync(base64);

            _logger.LogInformation("[Background] Order #{Id} queued.", order.OrderId);
            return req.CreateResponse(HttpStatusCode.OK);
        }
    }

    public class OrderMessageModel
    {
        public string OrderId { get; set; } = Guid.NewGuid().ToString()[..8];
        public string CustomerEmail { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending";
    }
}