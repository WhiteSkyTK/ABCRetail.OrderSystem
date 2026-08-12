using Azure.Storage.Files.Shares;
using ABCRetail.OrderSystem.Interfaces;
using System.Text;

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

        public async Task UploadLogAsync(Stream fileStream, string fileName)
        {
            var dir = _shareClient.GetRootDirectoryClient();
            var fileClient = dir.GetFileClient(fileName);
            await fileClient.CreateAsync(fileStream.Length);
            await fileClient.UploadRangeAsync(new Azure.HttpRange(0, fileStream.Length), fileStream);
        }

        public async Task<List<string>> ListLogsAsync()
        {
            var logs = new List<string>();
            var dir = _shareClient.GetRootDirectoryClient();
            await foreach (var item in dir.GetFilesAndDirectoriesAsync())
                if (!item.IsDirectory) logs.Add(item.Name);
            return logs;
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

        // Called by FunctionBridgeService for automatic background logging
        public async Task AppendLogAsync(string category, string message)
        {
            var dir = _shareClient.GetRootDirectoryClient();
            string name = $"log_{DateTime.UtcNow:yyyy-MM-dd}.txt";
            var fileClient = dir.GetFileClient(name);
            string line = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss UTC}] [{category}] {message}\n";
            byte[] bytes = Encoding.UTF8.GetBytes(line);

            if (!await fileClient.ExistsAsync())
            {
                using var ms = new MemoryStream(bytes);
                await fileClient.CreateAsync(ms.Length);
                await fileClient.UploadRangeAsync(new Azure.HttpRange(0, ms.Length), ms);
            }
            else
            {
                var download = await fileClient.DownloadAsync();
                using var rdr = new StreamReader(download.Value.Content);
                string exist = await rdr.ReadToEndAsync();
                byte[] all = Encoding.UTF8.GetBytes(exist + line);
                using var ns = new MemoryStream(all);
                await fileClient.CreateAsync(ns.Length);
                await fileClient.UploadRangeAsync(new Azure.HttpRange(0, ns.Length), ns);
            }
        }
    }
}