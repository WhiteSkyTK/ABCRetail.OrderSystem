// Services/BlobStorageService.cs
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using ABCRetail.OrderSystem.Interfaces;

namespace ABCRetail.OrderSystem.Services
{
    public class BlobStorageService : IBlobStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public BlobStorageService(string connectionString)
        {
            var serviceClient = new BlobServiceClient(connectionString);
            _containerClient = serviceClient.GetBlobContainerClient("product-images");
            // PublicAccessType.None is required because your Azure storage account
            // has public access disabled at the account level.
            // Images are still accessible in your app via the SDK using your account key.
            _containerClient.CreateIfNotExists(PublicAccessType.None);
        }

        public async Task DeleteImageAsync(string blobName)
        {
            var blobClient = _containerClient.GetBlobClient(blobName);
            await blobClient.DeleteIfExistsAsync();
        }

        public async Task<List<string>> GetAllImagesAsync()
        {
            var imageUrls = new List<string>();
            var blobs = _containerClient.GetBlobsAsync();
            await foreach (var blob in blobs)
            {
                var blobClient = _containerClient.GetBlobClient(blob.Name);
                // Generate a SAS URL valid for 1 hour
                var sasUri = blobClient.GenerateSasUri(
                    Azure.Storage.Sas.BlobSasPermissions.Read,
                    DateTimeOffset.UtcNow.AddHours(1));
                imageUrls.Add(sasUri.ToString());
            }
            return imageUrls;
        }

        public async Task<string> UploadImageAsync(Stream fileStream, string fileName)
        {
            var blobClient = _containerClient.GetBlobClient(fileName);
            await blobClient.UploadAsync(fileStream, overwrite: true);
            return blobClient.Uri.ToString();
        }
    }
}