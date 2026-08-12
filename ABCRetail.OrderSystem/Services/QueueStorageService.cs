using Azure.Storage.Queues;
using ABCRetail.OrderSystem.Interfaces;
using System.Text;

namespace ABCRetail.OrderSystem.Services
{
    public class QueueStorageService : IQueueStorageService
    {
        private readonly QueueClient _queueClient;

        public QueueStorageService(string connectionString)
        {
            _queueClient = new QueueClient(connectionString, "order-processing");
            _queueClient.CreateIfNotExists();
        }

        public async Task SendMessageAsync(string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            var base64 = Convert.ToBase64String(bytes);
            await _queueClient.SendMessageAsync(base64);
        }

        public async Task<List<string>> ReceiveMessagesAsync()
        {
            var list = new List<string>();
            var peeked = await _queueClient.PeekMessagesAsync(maxMessages: 10);
            foreach (var msg in peeked.Value)
            {
                var bytes = Convert.FromBase64String(msg.MessageText);
                list.Add(Encoding.UTF8.GetString(bytes));
            }
            return list;
        }

        public async Task<string?> DequeueNextMessageAsync()
        {
            var response = await _queueClient.ReceiveMessagesAsync(maxMessages: 1);
            if (response.Value.Length == 0) return null;
            var msg = response.Value[0];
            var plainText = Encoding.UTF8.GetString(Convert.FromBase64String(msg.MessageText));
            await _queueClient.DeleteMessageAsync(msg.MessageId, msg.PopReceipt);
            return plainText;
        }
    }
}