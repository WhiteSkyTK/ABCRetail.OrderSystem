using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly IBlobStorageService _blobService;
        private readonly IOrderService _orderService;
        private readonly IQueueStorageService _queueService;
        private readonly IFunctionBridgeService _functions;
        private readonly ISeasonalEventService _eventService;
        private readonly ILogger<AdminProductController> _logger;

        public AdminProductController(
            IProductService productService,
            IBlobStorageService blobService,
            IOrderService orderService,
            IQueueStorageService queueService,
            IFunctionBridgeService functions,
            ISeasonalEventService eventService,
            ILogger<AdminProductController> logger)
        {
            _productService = productService;
            _blobService = blobService;
            _orderService = orderService;
            _queueService = queueService;
            _functions = functions;
            _eventService = eventService;
            _logger = logger;
        }

        // GET: /AdminProduct — list all products
        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetAllProductsAsync();
            foreach (var p in products)
                if (!string.IsNullOrEmpty(p.ImageName))
                    ViewData[$"img_{p.RowKey}"] = _blobService.GetSasUrl(p.ImageName);
            return View(products);
        }

        // GET: /AdminProduct/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.CategoryList = await GetCategoryListAsync();
            return View();
        }

        // POST: /AdminProduct/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile? imageFile)
        {
            ModelState.Remove(nameof(Product.RowKey));
            ModelState.Remove(nameof(Product.PartitionKey));
            ModelState.Remove(nameof(Product.ETag));
            ModelState.Remove(nameof(Product.Timestamp));
            ModelState.Remove(nameof(Product.ImageName));

            if (!ModelState.IsValid)
            {
                ViewBag.CategoryList = await GetCategoryListAsync();
                return View(product);
            }

            try
            {
                // Upload image if provided
                if (imageFile != null && imageFile.Length > 0)
                {
                    using var stream = imageFile.OpenReadStream();
                    await _blobService.UploadImageAsync(stream, imageFile.FileName);
                    product.ImageName = imageFile.FileName;

                    // Background: call Azure Function
                    imageFile.OpenReadStream().Seek(0, SeekOrigin.Begin);
                    await _functions.UploadMediaAsync(imageFile.OpenReadStream(), imageFile.FileName);
                }

                await _productService.AddProductAsync(product);
                await _functions.ArchiveLogAsync("ADMIN",
                    $"Product added: {product.Name} | Category: {product.Category} | " +
                    $"Price: R{product.Price:F2} | Stock: {product.StockQuantity}");

                TempData["Success"] = $"{product.Name} added to the catalogue.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding product {Name}.", product.Name);
                ModelState.AddModelError(string.Empty, "Could not save product. Please try again.");
                return View(product);
            }
        }

        // GET: /AdminProduct/Edit/{id}
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest("No product ID provided.");
            var product = await _productService.GetProductAsync(id);
            if (product == null) return NotFound("Product not found.");

            ViewBag.CategoryList = await GetCategoryListAsync();
            ViewBag.CurrentImageUrl = string.IsNullOrEmpty(product.ImageName)
                ? null
                : _blobService.GetSasUrl(product.ImageName);

            return View(product);
        }

        // POST: /AdminProduct/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product, IFormFile? imageFile)
        {
            ModelState.Remove(nameof(Product.ETag));
            ModelState.Remove(nameof(Product.Timestamp));
            ModelState.Remove(nameof(Product.ImageName));

            if (!ModelState.IsValid)
            {
                ViewBag.CategoryList = await GetCategoryListAsync();
                ViewBag.CurrentImageUrl = string.IsNullOrEmpty(product.ImageName)
                    ? null
                    : _blobService.GetSasUrl(product.ImageName);
                return View(product);
            }

            try
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    using var stream = imageFile.OpenReadStream();
                    await _blobService.UploadImageAsync(stream, imageFile.FileName);
                    product.ImageName = imageFile.FileName;
                }

                await _productService.UpdateProductAsync(product);
                await _functions.ArchiveLogAsync("ADMIN",
                    $"Product updated: {product.Name} | Price: R{product.Price:F2} | " +
                    $"Stock: {product.StockQuantity}");

                TempData["Success"] = $"{product.Name} updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product {RowKey}.", product.RowKey);
                ModelState.AddModelError(string.Empty, "Could not update product.");
                return View(product);
            }
        }

        // POST: /AdminProduct/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var product = await _productService.GetProductAsync(id);
                await _productService.DeleteProductAsync(id);
                await _functions.ArchiveLogAsync("ADMIN",
                    $"Product deleted: {product?.Name ?? id}");
                TempData["Success"] = "Product deleted.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product {Id}.", id);
                TempData["Error"] = "Could not delete product.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminProduct/Orders — view all orders
        public async Task<IActionResult> Orders()
        {
            var orders = await _orderService.GetAllOrdersAsync();
            return View(orders);
        }

        // POST: /AdminProduct/ProcessOrder — dequeue + update status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessOrder(string orderId, string rowKey)
        {
            try
            {
                await _orderService.UpdateOrderStatusAsync(rowKey, "Processed");
                await _queueService.DequeueNextMessageAsync();
                await _functions.ArchiveLogAsync("ORDER",
                    $"Order {orderId} processed by admin {User.Identity?.Name}");
                TempData["Success"] = $"Order {orderId} marked as Processed.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing order {Id}.", orderId);
                TempData["Error"] = "Could not process order.";
            }
            return RedirectToAction(nameof(Orders));
        }

        private async Task<List<string>> GetCategoryListAsync()
        {
            // Combine hardcoded defaults with any custom categories already in the DB
            var existing = await _productService.GetCategoriesAsync();
            var defaults = new List<string>
    {
        "Accessories", "Audio", "Gaming Console", "Laptop",
        "Small Appliances", "Smartphone", "TV & Display", "Wearables"
    };
            return defaults.Union(existing).OrderBy(c => c).ToList();
        }

        // ── Seasonal Events ──────────────────────────────────────────

        public async Task<IActionResult> SeasonalEvents()
        {
            var events = await _eventService.GetAllEventsAsync();
            return View(events);
        }

        public IActionResult CreateEvent()
        {
            ViewBag.Themes = GetThemeList();
            return View(new SeasonalEvent
            {
                StartDate = DateTimeOffset.UtcNow,
                EndDate = DateTimeOffset.UtcNow.AddDays(7)
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEvent(SeasonalEvent evt)
        {
            ModelState.Remove(nameof(SeasonalEvent.RowKey));
            ModelState.Remove(nameof(SeasonalEvent.PartitionKey));
            ModelState.Remove(nameof(SeasonalEvent.ETag));
            ModelState.Remove(nameof(SeasonalEvent.Timestamp));

            if (!ModelState.IsValid)
            {
                ViewBag.Themes = GetThemeList();
                return View(evt);
            }
            await _eventService.AddEventAsync(evt);
            await _functions.ArchiveLogAsync("ADMIN", $"Seasonal event created: {evt.Title}");
            TempData["Success"] = $"Event '{evt.Title}' created.";
            return RedirectToAction(nameof(SeasonalEvents));
        }

        public async Task<IActionResult> EditEvent(string id)
        {
            var evt = await _eventService.GetEventAsync(id);
            if (evt == null) return NotFound();
            ViewBag.Themes = GetThemeList();
            return View(evt);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEvent(SeasonalEvent evt)
        {
            ModelState.Remove(nameof(SeasonalEvent.ETag));
            ModelState.Remove(nameof(SeasonalEvent.Timestamp));
            if (!ModelState.IsValid)
            {
                ViewBag.Themes = GetThemeList();
                return View(evt);
            }
            await _eventService.UpdateEventAsync(evt);
            await _functions.ArchiveLogAsync("ADMIN", $"Seasonal event updated: {evt.Title}");
            TempData["Success"] = $"Event '{evt.Title}' updated.";
            return RedirectToAction(nameof(SeasonalEvents));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEvent(string id)
        {
            var evt = await _eventService.GetEventAsync(id);
            await _eventService.DeleteEventAsync(id);
            await _functions.ArchiveLogAsync("ADMIN", $"Seasonal event deleted: {evt?.Title ?? id}");
            TempData["Success"] = "Event deleted.";
            return RedirectToAction(nameof(SeasonalEvents));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEvent(string id, bool isActive)
        {
            await _eventService.ToggleActiveAsync(id, isActive);
            TempData["Success"] = isActive ? "Event activated." : "Event deactivated.";
            return RedirectToAction(nameof(SeasonalEvents));
        }

        private static List<(string Value, string Label)> GetThemeList() =>
            new()
            {
        ("default",    "Default (Blue)"),
        ("christmas",  "🎄 Christmas"),
        ("blackfriday","🖤 Black Friday"),
        ("newyear",    "🎆 New Year"),
        ("womensday",  "💜 Women's Day (9 Aug)"),
        ("heritage",   "🟢 Heritage Day (24 Sep)"),
        ("freedomday", "🇿🇦 Freedom Day (27 Apr)")
            };
    }
}