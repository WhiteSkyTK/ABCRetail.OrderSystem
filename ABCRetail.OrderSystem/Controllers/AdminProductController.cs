using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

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
            IProductService productService, IBlobStorageService blobService,
            IOrderService orderService, IQueueStorageService queueService,
            IFunctionBridgeService functions, ISeasonalEventService eventService,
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

        // ============ PRODUCTS ============

        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetAllProductsAsync();
            foreach (var p in products)
                if (!string.IsNullOrEmpty(p.ImageName))
                    ViewData[$"img_{p.RowKey}"] = _blobService.GetSasUrl(p.ImageName);
            return View(products);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.CategoryList = await GetCategoryListAsync();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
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
                if (imageFile != null && imageFile.Length > 0)
                {
                    using var stream = imageFile.OpenReadStream();
                    await _blobService.UploadImageAsync(stream, imageFile.FileName);
                    product.ImageName = imageFile.FileName;
                    await _functions.UploadMediaAsync(imageFile.OpenReadStream(), imageFile.FileName);
                }
                else
                {
                    string? selected = Request.Form["SelectedImageName"].ToString();
                    if (!string.IsNullOrEmpty(selected)) product.ImageName = selected;
                }

                await _productService.AddProductAsync(product);
                await _functions.ArchiveLogAsync("PRODUCT",
                    $"Product added: {product.Name} | Category: {product.Category} | Price: R{product.Price:F2} | Stock: {product.StockQuantity}");

                TempData["Success"] = $"{product.Name} added to the catalogue.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding product {Name}.", product.Name);
                ModelState.AddModelError(string.Empty, "Could not save product. Please try again.");
                ViewBag.CategoryList = await GetCategoryListAsync();
                return View(product);
            }
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest("No product ID provided.");
            var product = await _productService.GetProductAsync(id);
            if (product == null) return NotFound("Product not found.");
            ViewBag.CategoryList = await GetCategoryListAsync();
            ViewBag.CurrentImageUrl = string.IsNullOrEmpty(product.ImageName) ? null : _blobService.GetSasUrl(product.ImageName);
            return View(product);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product, IFormFile? imageFile)
        {
            ModelState.Remove(nameof(Product.ETag));
            ModelState.Remove(nameof(Product.Timestamp));
            ModelState.Remove(nameof(Product.ImageName));

            if (!ModelState.IsValid)
            {
                ViewBag.CategoryList = await GetCategoryListAsync();
                ViewBag.CurrentImageUrl = string.IsNullOrEmpty(product.ImageName) ? null : _blobService.GetSasUrl(product.ImageName);
                return View(product);
            }

            try
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    using var stream = imageFile.OpenReadStream();
                    await _blobService.UploadImageAsync(stream, imageFile.FileName);
                    product.ImageName = imageFile.FileName;
                    await _functions.UploadMediaAsync(imageFile.OpenReadStream(), imageFile.FileName);
                }
                else
                {
                    string? picked = Request.Form["SelectedImageName"].ToString();
                    if (!string.IsNullOrEmpty(picked)) product.ImageName = picked;
                }

                await _productService.UpdateProductAsync(product);
                await _functions.ArchiveLogAsync("PRODUCT",
                    $"Product updated: {product.Name} | Price: R{product.Price:F2} | Stock: {product.StockQuantity}");

                TempData["Success"] = $"{product.Name} updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product {RowKey}.", product.RowKey);
                ModelState.AddModelError(string.Empty, "Could not update product.");
                ViewBag.CategoryList = await GetCategoryListAsync();
                return View(product);
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var product = await _productService.GetProductAsync(id);
                await _productService.DeleteProductAsync(id);
                await _functions.ArchiveLogAsync("PRODUCT", $"Product deleted: {product?.Name ?? id}");
                TempData["Success"] = "Product deleted.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product {Id}.", id);
                TempData["Error"] = "Could not delete product.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task<List<string>> GetCategoryListAsync()
        {
            var existing = await _productService.GetCategoriesAsync();
            var defaults = new List<string> { "Accessories", "Audio", "Gaming Console", "Laptop",
                "Small Appliances", "Smartphone", "TV & Display", "Wearables" };
            return defaults.Union(existing).OrderBy(c => c).ToList();
        }

        // ============ ORDERS ============

        public async Task<IActionResult> Orders()
        {
            var orders = await _orderService.GetAllOrdersAsync();
            return View(orders);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditOrderStatus(string rowKey, string status)
        {
            try
            {
                var order = await _orderService.GetOrderAsync(rowKey);
                await _orderService.UpdateOrderStatusAsync(rowKey, status);
                await _functions.ArchiveLogAsync("ORDER",
                    $"Order {order?.OrderId ?? rowKey} status changed to {status} by {User.Identity?.Name}");

                if (status == "Processed" && order != null)
                    await _functions.ArchiveLogAsync("EMAIL",
                        $"Order confirmation email simulated → {order.CustomerEmail}: Your order {order.OrderId} has been processed.");

                TempData["Success"] = $"Order status updated to {status}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order status {RowKey}.", rowKey);
                TempData["Error"] = "Could not update order status.";
            }
            return RedirectToAction(nameof(Orders));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrder(string rowKey, string orderId)
        {
            try
            {
                await _orderService.DeleteOrderAsync(rowKey);
                await _functions.ArchiveLogAsync("ORDER", $"Order {orderId} deleted by admin {User.Identity?.Name}");
                TempData["Success"] = $"Order {orderId} deleted.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting order {RowKey}.", rowKey);
                TempData["Error"] = "Could not delete order.";
            }
            return RedirectToAction(nameof(Orders));
        }

        // ============ SEASONAL EVENTS ============

        public async Task<IActionResult> SeasonalEvents()
        {
            var events = await _eventService.GetAllEventsAsync();
            return View(events);
        }

        // FIX: was missing "async" while calling await — this would not compile
        public async Task<IActionResult> CreateEvent()
        {
            ViewBag.Themes = GetThemeSelectList();
            ViewBag.AllProducts = await _productService.GetAllProductsAsync();
            return View(new SeasonalEvent { StartDate = DateTimeOffset.UtcNow, EndDate = DateTimeOffset.UtcNow.AddDays(7) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEvent(SeasonalEvent evt)
        {
            ModelState.Remove(nameof(SeasonalEvent.RowKey));
            ModelState.Remove(nameof(SeasonalEvent.PartitionKey));
            ModelState.Remove(nameof(SeasonalEvent.ETag));
            ModelState.Remove(nameof(SeasonalEvent.Timestamp));
            ModelState.Remove(nameof(SeasonalEvent.ProductIdsCsv));

            if (!ModelState.IsValid)
            {
                // FIX: was GetThemeList() — wrong type (Dictionary), crashed the view's asp-items cast.
                // Was also missing AllProducts — crashed the checkbox grid.
                ViewBag.Themes = GetThemeSelectList(evt.Theme);
                ViewBag.AllProducts = await _productService.GetAllProductsAsync();
                return View(evt);
            }

            evt.ProductIdsCsv = string.Join(",", Request.Form["SelectedProductIds"].ToArray());
            await _eventService.AddEventAsync(evt);
            await _functions.ArchiveLogAsync("ADMIN", $"Seasonal event created: {evt.Title}");
            TempData["Success"] = $"Event '{evt.Title}' created.";
            return RedirectToAction(nameof(SeasonalEvents));
        }

        public async Task<IActionResult> EditEvent(string id)
        {
            var evt = await _eventService.GetEventAsync(id);
            if (evt == null) return NotFound();
            ViewBag.Themes = GetThemeSelectList(evt.Theme);
            ViewBag.AllProducts = await _productService.GetAllProductsAsync();
            return View(evt);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEvent(SeasonalEvent evt)
        {
            ModelState.Remove(nameof(SeasonalEvent.ETag));
            ModelState.Remove(nameof(SeasonalEvent.Timestamp));
            ModelState.Remove(nameof(SeasonalEvent.ProductIdsCsv));

            if (!ModelState.IsValid)
            {
                ViewBag.Themes = GetThemeSelectList(evt.Theme);
                ViewBag.AllProducts = await _productService.GetAllProductsAsync();
                return View(evt);
            }

            evt.ProductIdsCsv = string.Join(",", Request.Form["SelectedProductIds"].ToArray());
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
        public async Task<IActionResult> ToggleEvent(string id)
        {
            var evt = await _eventService.GetEventAsync(id);
            if (evt == null)
            {
                TempData["Error"] = "Event not found.";
                return RedirectToAction(nameof(SeasonalEvents));
            }

            evt.IsActive = !evt.IsActive;
            await _eventService.UpdateEventAsync(evt);

            var verify = await _eventService.GetEventAsync(id);
            bool actualState = verify?.IsActive ?? evt.IsActive;

            TempData["Success"] = $"'{evt.Title}' {(actualState ? "activated" : "deactivated")}.";
            return RedirectToAction(nameof(SeasonalEvents));
        }

        private static Dictionary<string, string> GetThemeList() => new()
        {
            ["default"] = "Default (Blue)",
            ["christmas"] = "🎄 Christmas",
            ["blackfriday"] = "🖤 Black Friday",
            ["newyear"] = "🎆 New Year",
            ["womensday"] = "💜 Women's Day (9 Aug)",
            ["heritage"] = "🟢 Heritage Day (24 Sep)",
            ["freedomday"] = "🇿🇦 Freedom Day (27 Apr)"
        };

        private IEnumerable<SelectListItem> GetThemeSelectList(string currentTheme = "") =>
            GetThemeList().Select(t => new SelectListItem { Value = t.Key, Text = t.Value, Selected = t.Key == currentTheme });
    }
}