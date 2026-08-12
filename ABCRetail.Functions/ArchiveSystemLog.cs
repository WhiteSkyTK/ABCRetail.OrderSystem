using System.Net;
using System.Text;
using System.Text.Json;
using Azure.Storage.Files.Shares;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace ABCRetail.Functions
{
    public class ArchiveSystemLog
    {
        private readonly ILogger _logger;
        public ArchiveSystemLog(ILoggerFactory loggerFactory)
            => _logger = loggerFactory.CreateLogger<ArchiveSystemLog>();

        [Function("ArchiveSystemLog")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            _logger.LogInformation("[Background] ArchiveSystemLog triggered.");

            string body = await new StreamReader(req.Body).ReadToEndAsync();
            var entry = JsonSerializer.Deserialize<LogEntryModel>(body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (entry == null || string.IsNullOrEmpty(entry.Message))
                return req.CreateResponse(HttpStatusCode.BadRequest);

            string cs = Environment.GetEnvironmentVariable("AzureWebJobsStorage")!;
            var share = new ShareClient(cs, "app-logs");
            await share.CreateIfNotExistsAsync();

            var dir = share.GetRootDirectoryClient();
            string fileName = $"log_{DateTime.UtcNow:yyyy-MM-dd}.txt";
            var fileClient = dir.GetFileClient(fileName);

            string newLine = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss UTC}] [{entry.Category}] {entry.Message}\n";

            if (!await fileClient.ExistsAsync())
            {
                // First entry of the day — create file
                byte[] bytes = Encoding.UTF8.GetBytes(newLine);
                using var ms = new MemoryStream(bytes);
                await fileClient.CreateAsync(ms.Length);
                await fileClient.UploadRangeAsync(new Azure.HttpRange(0, ms.Length), ms);
            }
            else
            {
                // Append: download existing, add new line, re-upload
                var download = await fileClient.DownloadAsync();
                using var reader = new StreamReader(download.Value.Content);
                string existing = await reader.ReadToEndAsync();

                byte[] newBytes = Encoding.UTF8.GetBytes(existing + newLine);
                using var newStream = new MemoryStream(newBytes);
                await fileClient.CreateAsync(newStream.Length);
                await fileClient.UploadRangeAsync(new Azure.HttpRange(0, newStream.Length), newStream);
            }

            _logger.LogInformation("[Background] Log entry written to {File}.", fileName);
            return req.CreateResponse(HttpStatusCode.OK);
        }
    }

    public class LogEntryModel
    {
        public string Category { get; set; } = "SYSTEM";
        public string Message { get; set; } = string.Empty;
    }
}