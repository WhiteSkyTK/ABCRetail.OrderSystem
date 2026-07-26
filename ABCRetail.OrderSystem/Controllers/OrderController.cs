// Controllers/OrderController.cs
using ABCRetail.OrderSystem.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly IQueueStorageService _queueService;

        // Constructor injection — same pattern as CustomerController
        public OrderController(IQueueStorageService queueService)
        {
            _queueService = queueService;
        }

        // GET: /Order
        public async Task<IActionResult> Index()
        {
            // Note: ReceiveMessagesAsync matches your IQueueStorageService interface
            var messages = await _queueService.ReceiveMessagesAsync();
            return View(messages);
        }

        // POST: /Order/Send
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
                await _queueService.SendMessageAsync(message);
            return RedirectToAction(nameof(Index));
        }
    }
}