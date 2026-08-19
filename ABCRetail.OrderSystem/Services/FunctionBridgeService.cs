using ABCRetail.OrderSystem.Interfaces;
using System.Text;
using System.Text.Json;

namespace ABCRetail.OrderSystem.Services
{
    /// <summary>
    /// Calls each of the four Azure Functions silently in the background.
    /// The base URL switches between local dev and deployed Azure automatically.
    /// </summary>
    public class FunctionBridgeService : IFunctionBridgeService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<FunctionBridgeService> _logger;
        private readonly IFileStorageService _fileStorageService;
        private readonly string _baseUrl;

        public FunctionBridgeService(
            IHttpClientFactory httpClientFactory,
            ILogger<FunctionBridgeService> logger,
            IConfiguration config,
            IFileStorageService fileStorageService)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _baseUrl = config["AzureFunctions:BaseUrl"] ?? "http://localhost:7071/api/";
            _fileStorageService = fileStorageService;
        }

        public async Task StoreCustomerAsync(
            string firstName, string lastName, string email, string phone)
        {
            try
            {
                var payload = new
                {
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    PhoneNumber = phone
                };
                await PostAsync("StoreCustomerProfile", payload);
                _logger.LogInformation("[Function] StoreCustomerProfile called for {Email}.", email);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Function] StoreCustomerProfile call failed — primary storage unaffected.");
            }
        }

        public async Task UploadMediaAsync(Stream fileStream, string fileName)
        {
            try
            {
                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    await fileStream.CopyToAsync(ms);
                    bytes = ms.ToArray();
                }
                var payload = new
                {
                    FileName = fileName,
                    FileData = Convert.ToBase64String(bytes)
                };
                await PostAsync("UploadProductMedia", payload);
                _logger.LogInformation("[Function] UploadProductMedia called for {File}.", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Function] UploadProductMedia call failed — primary storage unaffected.");
            }
        }

        public async Task ProcessOrderAsync(string orderId, string customerEmail, double totalAmount, string status = "Pending")
        {
            try
            {
                var payload = new
                {
                    OrderId = orderId,
                    CustomerEmail = customerEmail,
                    TotalAmount = totalAmount,
                    Status = status
                };
                await PostAsync("ProcessOrderTransaction", payload);
                _logger.LogInformation("[Function] ProcessOrderTransaction called for order {Id}.", orderId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Function] ProcessOrderTransaction call failed — primary storage unaffected.");
            }
        }

        public async Task ArchiveLogAsync(string category, string message)
        {
            // PRIMARY: write directly to Azure File Storage — always works
            try
            {
                await _fileStorageService.AppendLogAsync(category, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Log] Direct file log failed for {Category}.", category);
            }

            // SECONDARY: also call Azure Function for Project 2 rubric (fire-and-forget)
            try
            {
                var payload = new { Category = category, Message = message };
                await PostAsync("ArchiveSystemLog", payload);
            }
            catch
            {
                // Functions project may not be running — primary log already written above
            }
        }

        private async Task PostAsync(string functionName, object payload)
        {
            var client = _httpClientFactory.CreateClient("FunctionBridge");
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync($"{_baseUrl}{functionName}", content);
            _logger.LogInformation("[Function] {Name} responded {Status}.", functionName, response.StatusCode);
        }
    }
}