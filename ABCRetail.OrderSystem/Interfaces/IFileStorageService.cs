// Interfaces/IFileStorageService.cs
namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IFileStorageService
    {
        Task UploadLogAsync(Stream fileStream, string fileName);
        Task<List<string>> ListLogsAsync();
    }
}