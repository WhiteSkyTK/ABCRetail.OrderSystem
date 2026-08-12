// Interfaces/IBlobStorageService.cs
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IBlobStorageService
    {
        Task<string> UploadImageAsync(Stream fileStream, string fileName);
        Task<List<ProductImage>> GetAllImagesAsync();   // ← was List<string>
        Task DeleteImageAsync(string blobName);
        string GetSasUrl(string blobName);
    }
}