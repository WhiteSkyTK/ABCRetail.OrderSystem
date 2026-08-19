// Controllers/HomeController.cs
using System.Diagnostics;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ITableStorageService _tableStorageService;
        private readonly IBlobStorageService _blobStorageService;
        private readonly IQueueStorageService _queueStorageService;
        private readonly IFileStorageService _fileStorageService;

        // All four services are injected — each one provides data for a different
        // section of the dashboard.
        public HomeController(
            ILogger<HomeController> logger,
            ITableStorageService tableStorageService,
            IBlobStorageService blobStorageService,
            IQueueStorageService queueStorageService,
            IFileStorageService fileStorageService)
        {
            _logger = logger;
            _tableStorageService = tableStorageService;
            _blobStorageService = blobStorageService;
            _queueStorageService = queueStorageService;
            _fileStorageService = fileStorageService;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new DashboardViewModel();

            // ── Table Storage: customers ──────────────────────────────────────
            try
            {
                var customers = await _tableStorageService.GetAllCustomersAsync();
                vm.CustomerCount = customers.Count;
                vm.RecentCustomers = customers
                    .OrderByDescending(c => c.Timestamp)
                    .Take(3)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dashboard: could not load customer data.");
                vm.CustomerError = true;
            }

            // ── Blob Storage: product images ──────────────────────────────────
            try
            {
                var images = await _blobStorageService.GetAllImagesAsync();
                vm.ImageCount = images.Count;
                vm.RecentImages = images.Take(3).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dashboard: could not load image data.");
                vm.ImageError = true;
            }

            // ── Queue Storage: order messages ─────────────────────────────────
            try
            {
                var messages = await _queueStorageService.ReceiveMessagesAsync();
                vm.QueueMessageCount = messages.Count;
                vm.RecentMessages = messages.Take(3).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dashboard: could not load queue data.");
                vm.QueueError = true;
            }

            // ── File Storage: log files ───────────────────────────────────────
            try
            {
                var logs = await _fileStorageService.ListLogsAsync();
                vm.LogFileCount = logs.Count;
                vm.RecentLogs = logs.Take(3).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dashboard: could not load log data.");
                vm.LogError = true;
            }

            try
            {
                var eventService = HttpContext.RequestServices
                    .GetRequiredService<ISeasonalEventService>();
                vm.ActiveEvents = await eventService.GetActiveEventsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dashboard: could not load seasonal events.");
            }

            return View(vm);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}