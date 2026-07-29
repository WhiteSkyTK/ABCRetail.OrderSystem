// Services/QueueStorageService.cs
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using ABCRetail.OrderSystem.Interfaces;
using System.Text;

namespace ABCRetail.OrderSystem.Services
{
    public class QueueStorageService : IQueueStorageService
    {
        private readonly QueueClient _queueClient;

        public QueueStorageService(string connectionString)
        {
            // Queue names must be all lowercase and use hyphens
            _queueClient = new QueueClient(connectionString, "order-processing");
            _queueClient.CreateIfNotExists();
        }

        public async Task<List<string>> ReceiveMessagesAsync()
        {
            var messagesList = new List<string>();

            // Peek at the messages without removing them from the queue for dashboard display
            Azure.Storage.Queues.Models.PeekedMessage[] peekedMessages = await _queueClient.PeekMessagesAsync(maxMessages: 10); ;

            foreach (var message in peekedMessages)
            {
                // Decode Base64 string back to normal text
                var plainTextBytes = Convert.FromBase64String(message.MessageText);
                messagesList.Add(Encoding.UTF8.GetString(plainTextBytes));
            }

            return messagesList;
        }

        public async Task SendMessageAsync(string message)
        {
            // Encode the string to Base64 to ensure secure transit
            var plainTextBytes = Encoding.UTF8.GetBytes(message);
            var base64Message = Convert.ToBase64String(plainTextBytes);

            await _queueClient.SendMessageAsync(base64Message);
        }

        public async Task<string?> DequeueNextMessageAsync()
        {
            // ReceiveMessages (not Peek) returns the message WITH its ID and popReceipt
            // so we can permanently delete it after reading
            var response = await _queueClient.ReceiveMessagesAsync(maxMessages: 1);
            if (response.Value.Length == 0) return null;

            var msg = response.Value[0];
            var plainText = Encoding.UTF8.GetString(Convert.FromBase64String(msg.MessageText));

            await _queueClient.DeleteMessageAsync(msg.MessageId, msg.PopReceipt);
            return plainText;
        }
    }
}