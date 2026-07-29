// Services/BlobStorageService.cs
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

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

        public async Task<List<ProductImage>> GetAllImagesAsync()
        {
            var images = new List<ProductImage>();
            await foreach (var blob in _containerClient.GetBlobsAsync())
            {
                var blobClient = _containerClient.GetBlobClient(blob.Name);
                var sasUri = blobClient.GenerateSasUri(
                    Azure.Storage.Sas.BlobSasPermissions.Read,
                    DateTimeOffset.UtcNow.AddHours(1));

                images.Add(new ProductImage
                {
                    Name = blob.Name,
                    SasUrl = sasUri.ToString()
                });
            }
            return images;
        }

        public async Task<string> UploadImageAsync(Stream fileStream, string fileName)
        {
            var blobClient = _containerClient.GetBlobClient(fileName);
            await blobClient.UploadAsync(fileStream, overwrite: true);
            return blobClient.Uri.ToString();
        }
    }
}