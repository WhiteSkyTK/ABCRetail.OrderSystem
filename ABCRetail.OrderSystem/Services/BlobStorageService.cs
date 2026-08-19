using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Services
{
    public class BlobStorageService : IBlobStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public BlobStorageService(string connectionString)
        {
            var serviceClient = new BlobServiceClient(connectionString);
            _containerClient = serviceClient.GetBlobContainerClient("product-images");
            _containerClient.CreateIfNotExists(PublicAccessType.None);
        }

        public async Task<string> UploadImageAsync(Stream fileStream, string fileName)
        {
            var blobClient = _containerClient.GetBlobClient(fileName);
            await blobClient.UploadAsync(fileStream, overwrite: true);
            return blobClient.Uri.ToString();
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
                images.Add(new ProductImage { Name = blob.Name, SasUrl = sasUri.ToString() });
            }
            return images;
        }

        public async Task DeleteImageAsync(string blobName)
        {
            await _containerClient.GetBlobClient(blobName).DeleteIfExistsAsync();
        }

        // Used by ProductService to get a SAS URL for a specific blob by name
        public string GetSasUrl(string blobName)
        {
            if (string.IsNullOrEmpty(blobName)) return string.Empty;   // ← add this line

            var blobClient = _containerClient.GetBlobClient(blobName);
            return blobClient.ExistsAsync().Result.Value
                ? blobClient.GenerateSasUri(
                    Azure.Storage.Sas.BlobSasPermissions.Read,
                    DateTimeOffset.UtcNow.AddHours(2)).ToString()
                : string.Empty;
        }
    
    }
}