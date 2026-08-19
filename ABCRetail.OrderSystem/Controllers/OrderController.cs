using ABCRetail.OrderSystem.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;

namespace ABCRetail.OrderSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly IQueueStorageService _queueService;
        private readonly IOrderService _orderService;
        private readonly IFunctionBridgeService _functions;
        private readonly ILogger<OrderController> _logger;
        private static readonly string[] Chain = { "Pending", "Processing", "Processed" };

        public OrderController(IQueueStorageService queueService, IOrderService orderService,
            IFunctionBridgeService functions, ILogger<OrderController> logger)
        {
            _queueService = queueService;
            _orderService = orderService;
            _functions = functions;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try { return View(await _queueService.ReceiveMessagesAsync()); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading queue messages.");
                TempData["Error"] = "Could not load messages from Azure Queue.";
                return View(new List<string>());
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                TempData["Error"] = "Message cannot be empty.";
                return RedirectToAction(nameof(Index));
            }
            try { await _queueService.SendMessageAsync(message); TempData["Success"] = "Message added to the queue."; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending queue message.");
                TempData["Error"] = "Could not send the message.";
            }
            return RedirectToAction(nameof(Index));
        }

        // Reads the [RK:xxxx] tag embedded in a queue message and advances that
        // order one step: Pending -> Processing -> Processed. This is the actual
        // link between "processing the queue" and the order's real status.
        private async Task AdvanceOrderFromMessage(string? msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            var m = Regex.Match(msg, @"\[RK:([a-fA-F0-9\-]+)\]");
            if (!m.Success) return;

            var order = await _orderService.GetOrderAsync(m.Groups[1].Value);
            if (order == null) return;

            int i = Array.IndexOf(Chain, order.Status);
            if (i >= 0 && i < Chain.Length - 1)
            {
                await _orderService.UpdateOrderStatusAsync(order.RowKey, Chain[i + 1]);
                await _functions.ArchiveLogAsync("ORDER",
                    $"Order {order.OrderId} advanced {order.Status} → {Chain[i + 1]} via queue processing");
            }
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Dequeue()
        {
            try
            {
                var processed = await _queueService.DequeueNextMessageAsync();
                await AdvanceOrderFromMessage(processed);
                TempData["Success"] = processed != null
                    ? "Message processed and the linked order was advanced."
                    : "Queue is empty — no messages to process.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dequeuing message.");
                TempData["Error"] = "Could not process the next message.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> DequeueSpecific(int position)
        {
            try
            {
                string? processed = null;
                for (int i = 0; i < position; i++)
                    processed = await _queueService.DequeueNextMessageAsync();
                await AdvanceOrderFromMessage(processed);
                TempData["Success"] = $"Message {position} processed and its order was advanced.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dequeuing position {Position}.", position);
                TempData["Error"] = "Could not process that message.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> ClearQueue()
        {
            try
            {
                int count = 0; string? msg;
                while (count < 100 && (msg = await _queueService.DequeueNextMessageAsync()) != null) count++;
                await _functions.ArchiveLogAsync("QUEUE", $"Queue cleared by admin {User.Identity?.Name} — {count} message(s) removed");
                TempData["Success"] = $"Queue cleared — {count} message(s) removed.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing queue.");
                TempData["Error"] = "Could not clear the queue.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}