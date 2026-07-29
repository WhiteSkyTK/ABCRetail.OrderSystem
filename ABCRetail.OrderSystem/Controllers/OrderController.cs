using ABCRetail.OrderSystem.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly IQueueStorageService _queueService;
        private readonly ILogger<OrderController> _logger;

        public OrderController(IQueueStorageService queueService,
                               ILogger<OrderController> logger)
        {
            _queueService = queueService;
            _logger = logger;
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
                TempData["Success"] = "Message added to the queue.";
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