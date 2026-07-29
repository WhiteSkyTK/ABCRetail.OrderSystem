// Interfaces/IQueueStorageService.cs
namespace ABCRetail.OrderSystem.Interfaces
{
    public interface IQueueStorageService
    {
        Task SendMessageAsync(string message);
        Task<List<string>> ReceiveMessagesAsync();
        Task<string?> DequeueNextMessageAsync();
    }
}