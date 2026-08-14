using ABCRetail.OrderSystem.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly IQueueStorageService _queueService;
        private readonly ILogger<OrderController> _logger;
        private readonly IFunctionBridgeService _functions;

        public OrderController(IQueueStorageService queueService,
                       ILogger<OrderController> logger,
                       IFunctionBridgeService functions)
        {
            _queueService = queueService;
            _logger = logger;
            _functions = functions;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var messages = await _queueService.ReceiveMessagesAsync();
                return View(messages);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading queue messages.");
                TempData["Error"] = "Could not load messages from Azure Queue.";
                return View(new List<string>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                TempData["Error"] = "Message cannot be empty.";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                await _queueService.SendMessageAsync(message);
                string orderId = Guid.NewGuid().ToString()[..8].ToUpper();
                await _functions.ProcessOrderAsync(orderId, "customer@abcretail.co.za", 0, message);
                await _functions.ArchiveLogAsync("ORDER",
                    $"Order message queued. ID: {orderId} | Message: {message[..Math.Min(message.Length, 80)]}");
                TempData["Success"] = "Message added to the queue.";
                await _functions.ArchiveLogAsync("QUEUE",
    $"Manual queue message sent by {User.Identity?.Name}: {message[..Math.Min(message.Length, 80)]}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending queue message.");
                TempData["Error"] = "Could not send the message.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Dequeue()
        {
            try
            {
                var processed = await _queueService.DequeueNextMessageAsync();
                TempData["Success"] = processed != null
                    ? $"Processed: {processed}"
                    : "Queue is empty — no messages to process.";
                await _functions.ArchiveLogAsync("QUEUE",
    $"Message dequeued by admin {User.Identity?.Name}: {processed?[..Math.Min(processed.Length, 80)]}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dequeuing message.");
                TempData["Error"] = "Could not process the next message.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}