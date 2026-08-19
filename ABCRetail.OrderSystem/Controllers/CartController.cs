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
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string productId, int quantity = 1)
        {
            if (string.IsNullOrEmpty(productId))
            {
                TempData["Error"] = "Invalid product.";
                return RedirectToAction("Index", "Storefront");
            }

            var product = await _productService.GetProductAsync(productId);
            if (product == null)
            {
                TempData["Error"] = "Product not found.";
                return RedirectToAction("Index", "Storefront");
            }
            if (product.StockQuantity <= 0)
            {
                TempData["Error"] = $"{product.Name} is out of stock.";
                return RedirectToAction("Index", "Storefront");
            }

            var cart = GetCart();
            var existing = cart.FirstOrDefault(i => i.ProductId == productId);
            int alreadyInCart = existing?.Quantity ?? 0;
            int totalWanted = alreadyInCart + quantity;

            // Hard cap against physical stock
            if (totalWanted > product.StockQuantity)
            {
                int canAdd = product.StockQuantity - alreadyInCart;
                if (canAdd <= 0)
                {
                    TempData["Error"] =
                        $"You already have all {product.StockQuantity} available " +
                        $"unit(s) of {product.Name} in your cart.";
                }
                else
                {
                    TempData["Error"] =
                        $"Only {canAdd} more unit(s) of {product.Name} can be added " +
                        $"(stock: {product.StockQuantity}).";
                }
                return RedirectToAction("Index", "Storefront");
            }

            if (existing != null)
                existing.Quantity = totalWanted;
            else
                cart.Add(new CartItem
                {
                    ProductId = product.RowKey,
                    ProductName = product.Name,
                    ImageName = product.ImageName,
                    UnitPrice = product.Price,
                    Quantity = quantity
                });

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