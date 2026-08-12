// Interfaces/IFileStorageService.cs
namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IFileStorageService
    {
        Task UploadLogAsync(Stream fileStream, string fileName);
        Task<List<string>> ListLogsAsync();
        Task DeleteLogAsync(string fileName);
        Task<Stream> DownloadLogAsync(string fileName);
        Task AppendLogAsync(string category, string message);
    }
}