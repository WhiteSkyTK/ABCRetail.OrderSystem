using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ABCRetail.OrderSystem.Controllers
{
    public class CartController : Controller
    {
        private readonly IProductService _productService;
        private readonly IBlobStorageService _blobService;
        private const string CartKey = "ABCRetail_Cart";

        public CartController(IProductService productService, IBlobStorageService blobService)
        {
            _productService = productService;
            _blobService = blobService;
        }

        private List<CartItem> GetCart()
        {
            var json = HttpContext.Session.GetString(CartKey);
            return string.IsNullOrEmpty(json)
                ? new List<CartItem>()
                : JsonSerializer.Deserialize<List<CartItem>>(json) ?? new();
        }

        private void SaveCart(List<CartItem> cart)
            => HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));

        // GET: /Cart
        public IActionResult Index()
        {
            var cart = GetCart();
            foreach (var item in cart)
                ViewData[$"img_{item.ProductId}"] = _blobService.GetSasUrl(item.ImageName);
            ViewBag.Total = cart.Sum(i => i.Total);
            return View(cart);
        }

        // POST: /Cart/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string productId, int quantity = 1)
        {
            var product = await _productService.GetProductAsync(productId);
            if (product == null)
            {
                TempData["Error"] = "Product not found.";
                return RedirectToAction("Index", "Storefront");
            }
            if (product.StockQuantity < 1)
            {
                TempData["Error"] = $"{product.Name} is out of stock.";
                return RedirectToAction("Index", "Storefront");
            }

            var cart = GetCart();
            var existing = cart.FirstOrDefault(i => i.ProductId == productId);
            if (existing != null)
            {
                int newQty = existing.Quantity + quantity;
                if (newQty > product.StockQuantity)
                {
                    TempData["Error"] = $"Only {product.StockQuantity} available.";
                    return RedirectToAction("Index", "Storefront");
                }
                existing.Quantity = newQty;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = product.RowKey,
                    ProductName = product.Name,
                    ImageName = product.ImageName,
                    UnitPrice = product.Price,
                    Quantity = Math.Min(quantity, product.StockQuantity)
                });
            }

            SaveCart(cart);
            TempData["Success"] = $"{product.Name} added to cart.";
            return RedirectToAction("Index", "Storefront");
        }

        // POST: /Cart/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(string productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                if (quantity <= 0) cart.Remove(item);
                else item.Quantity = quantity;
            }
            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(string productId)
        {
            var cart = GetCart();
            cart.RemoveAll(i => i.ProductId == productId);
            SaveCart(cart);
            TempData["Success"] = "Item removed from cart.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CartKey);
            return RedirectToAction("Index", "Storefront");
        }

        public int GetCartCount() => GetCart().Sum(i => i.Quantity);
    }
}