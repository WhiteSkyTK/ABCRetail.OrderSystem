using System.Net;
using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace ABCRetail.Functions
{
    public class UploadProductMedia
    {
        private readonly ILogger _logger;
        public UploadProductMedia(ILoggerFactory loggerFactory)
            => _logger = loggerFactory.CreateLogger<UploadProductMedia>();

        [Function("UploadProductMedia")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            _logger.LogInformation("[Background] UploadProductMedia triggered.");

            string body = await new StreamReader(req.Body).ReadToEndAsync();
            var upload = JsonSerializer.Deserialize<ImageUploadModel>(body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (upload == null || string.IsNullOrEmpty(upload.FileData))
                return req.CreateResponse(HttpStatusCode.BadRequest);

            byte[] bytes = Convert.FromBase64String(upload.FileData);
            using var stream = new MemoryStream(bytes);

            string cs = Environment.GetEnvironmentVariable("AzureWebJobsStorage")!;
            var container = new BlobServiceClient(cs).GetBlobContainerClient("product-images");

            // PublicAccessType.None — required by your storage account security policy
            await container.CreateIfNotExistsAsync(PublicAccessType.None);
            await container.GetBlobClient(upload.FileName).UploadAsync(stream, overwrite: true);

            _logger.LogInformation("[Background] Image {File} stored in Azure Blobs.", upload.FileName);
            return req.CreateResponse(HttpStatusCode.OK);
        }
    }

    public class ImageUploadModel
    {
        public string FileName { get; set; } = string.Empty;
        public string FileData { get; set; } = string.Empty;
    }
}