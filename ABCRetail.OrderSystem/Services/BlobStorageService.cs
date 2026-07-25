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

            // Allow public read access to the blobs so images can render on the website
            _containerClient.CreateIfNotExists(PublicAccessType.Blob);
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
                imageUrls.Add(blobClient.Uri.ToString());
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