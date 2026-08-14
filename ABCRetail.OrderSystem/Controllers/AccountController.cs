using System.Security.Claims;
using ABCRetail.OrderSystem.Helpers;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly ITableStorageService _tableStorage;
        private readonly IFunctionBridgeService _functions;
        private readonly ILogger<AccountController> _logger;

        // Hardcoded admin — the "hidden" admin bypass.
        // Users registered through the app never get Role=Admin from the form.
        private const string AdminUsername = "admin";
        private const string AdminPassword = "Admin@2026";

        public AccountController(
            ITableStorageService tableStorage,
            IFunctionBridgeService functions,
            ILogger<AccountController> logger)
        {
            _tableStorage = tableStorage;
            _functions = functions;
            _logger = logger;
        }

        // ── GET /Account/Login ────────────────────────────────────────
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectBasedOnRole();
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // ── POST /Account/Login ───────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            string role = string.Empty;
            string username = string.Empty;

            // 1. Check hidden admin bypass first
            if (model.Username.Equals(AdminUsername, StringComparison.OrdinalIgnoreCase)
                && model.Password == AdminPassword)
            {
                role = "Admin";
                username = "admin";
            }
            else
            {
                // 2. Look up customer by email in Azure Tables
                var customer = await _tableStorage.GetCustomerByEmailAsync(model.Username);
                if (customer == null || !PasswordHasher.Verify(model.Password, customer.PasswordHash))
                {
                    ModelState.AddModelError(string.Empty, "Invalid email or password.");
                    return View(model);
                }
                role = customer.Role;          // "Customer" or "Admin"
                username = customer.Email;
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name,  username),
                new(ClaimTypes.Email, username),
                new(ClaimTypes.Role,  role)
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "CookieAuth"));
            await HttpContext.SignInAsync("CookieAuth", principal);

            await _functions.ArchiveLogAsync("AUTH",
                $"Login: {username} (Role: {role}) from {HttpContext.Connection.RemoteIpAddress}");

            _logger.LogInformation("User {Username} logged in as {Role}.", username, role);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectBasedOnRole(role);
        }

        // ── GET /Account/Register ─────────────────────────────────────
        [HttpGet]
        public IActionResult Register() => View();

        // ── POST /Account/Register ────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Check if email already registered
            var existing = await _tableStorage.GetCustomerByEmailAsync(model.Email);
            if (existing != null)
            {
                ModelState.AddModelError(nameof(model.Email),
                    "An account with this email already exists.");
                return View(model);
            }

            try
            {
                var customer = new CustomerProfile
                {
                    RowKey = Guid.NewGuid().ToString(),
                    PartitionKey = "RetailCustomer",
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    PhoneNumber = model.PhoneNumber,
                    PasswordHash = PasswordHasher.Hash(model.Password),
                    Role = "Customer"
                };
                await _tableStorage.AddCustomerAsync(customer);

                // Background: log + function bridge
                await _functions.StoreCustomerAsync(
                    model.FirstName, model.LastName, model.Email, model.PhoneNumber);
                await _functions.ArchiveLogAsync("AUTH",
                    $"New customer registered: {model.Email} ({model.FirstName} {model.LastName})");

                _logger.LogInformation("New customer registered: {Email}.", model.Email);

                TempData["Success"] = "Account created! Please log in.";
                return RedirectToAction(nameof(Login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering customer {Email}.", model.Email);
                ModelState.AddModelError(string.Empty,
                    "Could not create your account. Please try again.");
                return View(model);
            }
        }

        // ── POST /Account/Logout ──────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            string name = User.Identity?.Name ?? "Unknown";
            await HttpContext.SignOutAsync("CookieAuth");
            await _functions.ArchiveLogAsync("AUTH", $"Logout: {name}");
            return RedirectToAction("Index", "Storefront");
        }

        // ── GET /Account/AccessDenied ─────────────────────────────────
        public IActionResult AccessDenied() => View();

        private IActionResult RedirectBasedOnRole(string? role = null)
        {
            role ??= User.FindFirst(ClaimTypes.Role)?.Value ?? "Customer";
            return role == "Admin"
                ? RedirectToAction("Index", "AdminProduct")
                : RedirectToAction("Index", "Storefront");
        }
    }
}