// Interfaces/IBlobStorageService.cs
namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IBlobStorageService
    {
        Task<string> UploadImageAsync(Stream fileStream, string fileName);
        Task<List<string>> GetAllImagesAsync();
        Task DeleteImageAsync(string blobName);
    }
}