using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using ABCRetail.OrderSystem.Services;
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
        private readonly ITableStorageService _tableStorageService;   // ← add
        private readonly ILogger<StorefrontController> _logger;
        private readonly ISeasonalEventService _eventService;

        public StorefrontController(
            IProductService productService,
            IOrderService orderService,
            IBlobStorageService blobService,
            IQueueStorageService queueService,
            IFunctionBridgeService functions,
            ITableStorageService tableStorageService,
            ISeasonalEventService eventService,
            ILogger<StorefrontController> logger)
        {
            _productService = productService;
            _orderService = orderService;
            _blobService = blobService;
            _queueService = queueService;
            _functions = functions;
            _tableStorageService = tableStorageService;
            _eventService = eventService;
            _logger = logger;
        }

        // GET: /Storefront — main shop page
        public async Task<IActionResult> Index(string? category = null, string? search = null)
        {
            try
            {
                var products = string.IsNullOrEmpty(category)
                    ? await _productService.GetAllProductsAsync()
                    : await _productService.GetProductsByCategoryAsync(category);

                if (!string.IsNullOrEmpty(search))
                    products = products.Where(p =>
                        p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        p.Category.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        p.Description.Contains(search, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                foreach (var p in products)
                    if (!string.IsNullOrEmpty(p.ImageName))
                        ViewData[$"img_{p.RowKey}"] = _blobService.GetSasUrl(p.ImageName);

                ViewBag.Categories = await _productService.GetCategoriesAsync();
                ViewBag.SelectedCategory = category;
                ViewBag.SearchTerm = search;
                ViewBag.ActiveEvents = await _eventService.GetActiveEventsAsync();

                var discountMap = new Dictionary<string, int>();
                var activeEvts = ViewBag.ActiveEvents as List<SeasonalEvent> ?? new();
                foreach (var evt in activeEvts)
                    foreach (var pid in evt.GetProductIds())
                        if (!discountMap.ContainsKey(pid) || evt.DiscountPercent > discountMap[pid])
                            discountMap[pid] = evt.DiscountPercent;
                ViewBag.DiscountMap = discountMap;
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
                Quantity = Math.Max(1, quantity),
                ImageSasUrl = _blobService.GetSasUrl(product.ImageName)
            };

            // Autofill from Azure Tables if logged in
            if (User.Identity?.IsAuthenticated == true)
            {
                var email = User.Identity.Name ?? string.Empty;
                vm.CustomerEmail = email;
                var profile = await _tableStorageService.GetCustomerByEmailAsync(email);
                if (profile != null)
                {
                    vm.CustomerName = $"{profile.FirstName} {profile.LastName}";
                    vm.CustomerPhone = profile.PhoneNumber;
                }
            }

            return View(vm);
        }

        // POST: /Storefront/Checkout
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel vm)
        {
            ModelState.Remove(nameof(vm.ProductId));
            ModelState.Remove(nameof(vm.ProductName));
            ModelState.Remove(nameof(vm.ImageSasUrl));
            if (!ModelState.IsValid) return View(vm);

            try
            {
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
                await _productService.DecrementStockAsync(vm.ProductId, vm.Quantity);

                // [RK:...] links this message back to the order for automatic status advancement
                string queueMsg =
                    $"[RK:{order.RowKey}] Order {order.OrderId} | Customer: {vm.CustomerEmail} | " +
                    $"Product: {vm.ProductName} | Qty: {vm.Quantity} | Total: R{vm.TotalAmount:F2} | Status: Pending";
                await _queueService.SendMessageAsync(queueMsg);
                await _functions.ProcessOrderAsync(order.OrderId, vm.CustomerEmail, vm.TotalAmount, "Pending");

                string last4 = vm.CardNumber.Replace(" ", "");
                last4 = last4.Length >= 4 ? last4[^4..] : "****";
                await _functions.ArchiveLogAsync("PAYMENT",
                    $"Payment R{vm.TotalAmount:F2} processed for {vm.CustomerEmail} | Order: {order.OrderId} | Card: ****{last4}");
                await _functions.ArchiveLogAsync("ORDER",
                    $"New order {order.OrderId} placed by {vm.CustomerEmail} for {vm.ProductName} x{vm.Quantity} — R{vm.TotalAmount:F2}");

                TempData["Success"] = $"Payment successful! Order reference: {order.OrderId}";
                return RedirectToAction("Confirmation", new { orderId = order.OrderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error placing order.");
                ModelState.AddModelError(string.Empty, "Could not place your order. Please try again.");
                return View(vm);
            }
        }

        // GET: /Storefront/MyOrders
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> MyOrders()
        {
            try
            {
                string email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                                ?? User.Identity?.Name ?? string.Empty;
                var orders = await _orderService.GetOrdersByEmailAsync(email);
                return View(orders.OrderByDescending(o => o.Timestamp).ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading MyOrders.");
                return View(new List<Order>());
            }
        }

        // GET: /Storefront/CartCheckout — checkout using the session cart
        public async Task<IActionResult> CartCheckout()
        {
            var cartJson = HttpContext.Session.GetString("ABCRetail_Cart");
            if (string.IsNullOrEmpty(cartJson))
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }
            var cartItems = System.Text.Json.JsonSerializer
                .Deserialize<List<CartItem>>(cartJson) ?? new();

            // Pre-fill customer details if logged in
            var vm = new CartCheckoutViewModel
            {
                Items = cartItems,
                CustomerEmail = User.Identity?.Name ?? string.Empty
            };

            // If registered user, autofill their saved details
            if (!string.IsNullOrEmpty(vm.CustomerEmail))
            {
                var profile = await _tableStorageService.GetCustomerByEmailAsync(vm.CustomerEmail);
                if (profile != null)
                {
                    vm.CustomerName = $"{profile.FirstName} {profile.LastName}";
                    vm.CustomerPhone = profile.PhoneNumber;
                }
            }

            return View(vm);
        }

        // POST: /Storefront/CartCheckout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CartCheckout(CartCheckoutViewModel vm)
        {
            // ── Always use authenticated email so orders are linked to the account ──
            if (User.Identity?.IsAuthenticated == true)
                vm.CustomerEmail = User.Identity.Name ?? vm.CustomerEmail;

            ModelState.Remove(nameof(CartCheckoutViewModel.Items));
            if (!ModelState.IsValid)
            {
                // Re-populate items from session on validation failure
                var cartJson2 = HttpContext.Session.GetString("ABCRetail_Cart");
                if (!string.IsNullOrEmpty(cartJson2))
                    vm.Items = System.Text.Json.JsonSerializer
                        .Deserialize<List<CartItem>>(cartJson2) ?? new();
                return View(vm);
            }

            var cartJson = HttpContext.Session.GetString("ABCRetail_Cart");
            if (string.IsNullOrEmpty(cartJson))
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }
            var cartItems = System.Text.Json.JsonSerializer
                .Deserialize<List<CartItem>>(cartJson) ?? new();

            try
            {
                string masterOrderId =
                    $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

                foreach (var item in cartItems)
                {
                    var order = new Order
                    {
                        CustomerName = vm.CustomerName,
                        CustomerEmail = vm.CustomerEmail,
                        CustomerPhone = vm.CustomerPhone,
                        Address = vm.Address,
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        TotalAmount = item.Total,
                        Status = "Pending"
                    };
                    await _orderService.PlaceOrderAsync(order);
                    await _productService.DecrementStockAsync(item.ProductId, item.Quantity);

                    string queueMsg =
                        $"Order {order.OrderId} | {vm.CustomerEmail} | " +
                        $"{item.ProductName} x{item.Quantity} | R{item.Total:F2} | Pending";
                    await _queueService.SendMessageAsync(queueMsg);
                    await _functions.ProcessOrderAsync(order.OrderId, vm.CustomerEmail, item.Total);
                }

                double cartTotal = cartItems.Sum(i => i.Total);

                // Log payment (card details never logged — only last 4 digits)
                string last4 = vm.CardNumber.Replace(" ", "");
                last4 = last4.Length >= 4 ? last4[^4..] : "****";
                await _functions.ArchiveLogAsync("PAYMENT",
                    $"Payment R{cartTotal:F2} processed for {vm.CustomerEmail} | " +
                    $"Order: {masterOrderId} | Card: ****{last4}");

                await _functions.ArchiveLogAsync("ORDER",
                    $"Cart checkout {masterOrderId} by {vm.CustomerEmail} — " +
                    $"{cartItems.Count} item(s) — Total: R{cartTotal:F2}");

                HttpContext.Session.Remove("ABCRetail_Cart");
                TempData["Success"] = $"Payment successful! Order reference: {masterOrderId}";
                return RedirectToAction("Confirmation", new { orderId = masterOrderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error placing cart order for {Email}.", vm.CustomerEmail);
                ModelState.AddModelError(string.Empty, "Could not place your order. Please try again.");
                vm.Items = cartItems;
                return View(vm);
            }
        }

        // GET: /Storefront/Detail/{id}
        public async Task<IActionResult> Detail(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var product = await _productService.GetProductAsync(id);
            if (product == null) return NotFound();

            ViewBag.ImageUrl = _blobService.GetSasUrl(product.ImageName);
            ViewBag.Categories = await _productService.GetCategoriesAsync();

            var activeEvents = await _eventService.GetActiveEventsAsync();
            var discountMap = new Dictionary<string, int>();
            foreach (var evt in activeEvents)
                foreach (var pid in evt.GetProductIds())
                    if (!discountMap.ContainsKey(pid) || evt.DiscountPercent > discountMap[pid])
                        discountMap[pid] = evt.DiscountPercent;
            ViewBag.DiscountMap = discountMap;

            return View(product);
        }

        // GET: /Storefront/Confirmation?orderId=ORD-xxx
        public IActionResult Confirmation(string orderId)
        {
            ViewBag.OrderId = orderId;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken, Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> CancelOrder(string rowKey, string? reason)
        {
            var order = await _orderService.GetOrderAsync(rowKey);
            if (order == null || order.CustomerEmail != User.Identity?.Name)
            {
                TempData["Error"] = "Order not found.";
                return RedirectToAction(nameof(MyOrders));
            }
            if (order.Status is not ("Pending" or "Processing"))
            {
                TempData["Error"] = "This order can no longer be cancelled.";
                return RedirectToAction(nameof(MyOrders));
            }

            string finalReason = string.IsNullOrWhiteSpace(reason)
                ? "Cancelled by customer (no reason given)"
                : reason.Trim();

            await _orderService.UpdateOrderStatusAsync(rowKey, "Cancelled", finalReason);
            await _functions.ArchiveLogAsync("ORDER", $"Order {order.OrderId} cancelled by {User.Identity?.Name}: {finalReason}");
            TempData["Success"] = "Your order has been cancelled.";
            return RedirectToAction(nameof(MyOrders));
        }

        [HttpPost, ValidateAntiForgeryToken, Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> UpdateOrderContact(string rowKey, string phone, string address)
        {
            var order = await _orderService.GetOrderAsync(rowKey);
            if (order == null || order.CustomerEmail != User.Identity?.Name)
            {
                TempData["Error"] = "Order not found.";
                return RedirectToAction(nameof(MyOrders));
            }
            if (order.Status is not ("Pending" or "Processing"))
            {
                TempData["Error"] = "This order can no longer be edited.";
                return RedirectToAction(nameof(MyOrders));
            }

            await _orderService.UpdateOrderContactAsync(rowKey, phone, address);
            await _functions.ArchiveLogAsync("ORDER", $"Order {order.OrderId} shipping info updated by {User.Identity?.Name}");
            TempData["Success"] = "Shipping details updated.";
            return RedirectToAction(nameof(MyOrders));
        }
    }
}