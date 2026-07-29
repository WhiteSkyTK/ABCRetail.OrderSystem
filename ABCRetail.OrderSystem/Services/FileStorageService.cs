// Services/FileStorageService.css
using Azure.Storage.Files.Shares;
using ABCRetail.OrderSystem.Interfaces;

namespace ABCRetail.OrderSystem.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly ShareClient _shareClient;

        public FileStorageService(string connectionString)
        {
            _shareClient = new ShareClient(connectionString, "app-logs");
            _shareClient.CreateIfNotExists();
        }

        public async Task<List<string>> ListLogsAsync()
        {
            var logFiles = new List<string>();
            var directoryClient = _shareClient.GetRootDirectoryClient();

            var filesAndDirectories = directoryClient.GetFilesAndDirectoriesAsync();

            await foreach (var item in filesAndDirectories)
            {
                if (!item.IsDirectory)
                {
                    logFiles.Add(item.Name);
                }
            }

            return logFiles;
        }

        public async Task UploadLogAsync(Stream fileStream, string fileName)
        {
            var directoryClient = _shareClient.GetRootDirectoryClient();
            var fileClient = directoryClient.GetFileClient(fileName);

            // Create the file first with the expected size, then upload the stream
            await fileClient.CreateAsync(fileStream.Length);
            await fileClient.UploadRangeAsync(new Azure.HttpRange(0, fileStream.Length), fileStream);
        }

        public async Task DeleteLogAsync(string fileName)
        {
            var fileClient = _shareClient.GetRootDirectoryClient().GetFileClient(fileName);
            await fileClient.DeleteIfExistsAsync();
        }

        public async Task<Stream> DownloadLogAsync(string fileName)
        {
            var fileClient = _shareClient.GetRootDirectoryClient().GetFileClient(fileName);
            var response = await fileClient.DownloadAsync();
            return response.Value.Content;
        }
    }
}