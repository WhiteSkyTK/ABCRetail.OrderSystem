using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class StorefrontController : Controller
    {
        private readonly IProductService _productService;
        private readonly IOrderService _orderService;
        private readonly IBlobStorageService _blobService;
        private readonly IQueueStorageService _queueService;
        private readonly IFunctionBridgeService _functions;
        private readonly ILogger<StorefrontController> _logger;

        public StorefrontController(
            IProductService productService,
            IOrderService orderService,
            IBlobStorageService blobService,
            IQueueStorageService queueService,
            IFunctionBridgeService functions,
            ILogger<StorefrontController> logger)
        {
            _productService = productService;
            _orderService = orderService;
            _blobService = blobService;
            _queueService = queueService;
            _functions = functions;
            _logger = logger;
        }

        // GET: /Storefront — main shop page
        public async Task<IActionResult> Index(string? category = null)
        {
            try
            {
                var products = string.IsNullOrEmpty(category)
                    ? await _productService.GetAllProductsAsync()
                    : await _productService.GetProductsByCategoryAsync(category);

                // Attach SAS image URLs
                foreach (var p in products)
                    if (!string.IsNullOrEmpty(p.ImageName))
                        ViewData[$"img_{p.RowKey}"] = _blobService.GetSasUrl(p.ImageName);

                ViewBag.Categories = await _productService.GetCategoriesAsync();
                ViewBag.SelectedCategory = category;
                return View(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading storefront.");
                return View(new List<Product>());
            }
        }

        // GET: /Storefront/Checkout?productId=xxx&quantity=1
        public async Task<IActionResult> Checkout(string productId, int quantity = 1)
        {
            var product = await _productService.GetProductAsync(productId);
            if (product == null) return NotFound();

            if (product.StockQuantity < quantity)
            {
                TempData["Error"] = $"Only {product.StockQuantity} units available.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new CheckoutViewModel
            {
                ProductId = product.RowKey,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = quantity,
                ImageSasUrl = _blobService.GetSasUrl(product.ImageName)
            };

            // Pre-fill if user is logged in
            if (User.Identity?.IsAuthenticated == true)
                vm.CustomerEmail = User.Identity.Name ?? string.Empty;

            return View(vm);
        }

        // POST: /Storefront/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel vm)
        {
            ModelState.Remove(nameof(vm.ProductId));
            ModelState.Remove(nameof(vm.ProductName));
            ModelState.Remove(nameof(vm.ImageSasUrl));

            if (!ModelState.IsValid) return View(vm);

            try
            {
                // 1. Save order to Azure Tables
                var order = new Order
                {
                    CustomerName = vm.CustomerName,
                    CustomerEmail = vm.CustomerEmail,
                    CustomerPhone = vm.CustomerPhone,
                    Address = vm.Address,
                    ProductId = vm.ProductId,
                    ProductName = vm.ProductName,
                    Quantity = vm.Quantity,
                    TotalAmount = vm.TotalAmount
                };
                await _orderService.PlaceOrderAsync(order);

                // 2. Decrement stock
                await _productService.DecrementStockAsync(vm.ProductId, vm.Quantity);

                // 3. Push to Azure Queue automatically
                string queueMsg =
                    $"Order {order.OrderId} | Customer: {vm.CustomerEmail} | " +
                    $"Product: {vm.ProductName} | Qty: {vm.Quantity} | " +
                    $"Total: R{vm.TotalAmount:F2} | Status: Pending";
                await _queueService.SendMessageAsync(queueMsg);

                // 4. Background: call Azure Function + auto-log
                await _functions.ProcessOrderAsync(
                    order.OrderId, vm.CustomerEmail, vm.TotalAmount, "Pending");
                await _functions.ArchiveLogAsync("ORDER",
                    $"New order {order.OrderId} placed by {vm.CustomerEmail} " +
                    $"for {vm.ProductName} x{vm.Quantity} — R{vm.TotalAmount:F2}");

                _logger.LogInformation("Order {Id} placed by {Email}.",
                    order.OrderId, vm.CustomerEmail);

                TempData["Success"] =
                    $"Order {order.OrderId} placed successfully! " +
                    $"Confirmation sent to {vm.CustomerEmail}.";
                return RedirectToAction("Confirmation",
                    new { orderId = order.OrderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error placing order.");
                ModelState.AddModelError(string.Empty, "Could not place your order. Please try again.");
                return View(vm);
            }
        }

        // GET: /Storefront/Confirmation?orderId=ORD-xxx
        public IActionResult Confirmation(string orderId)
        {
            ViewBag.OrderId = orderId;
            return View();
        }
    }
}