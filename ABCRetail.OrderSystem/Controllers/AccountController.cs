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

            // 1. Check admin bypass — accepts "admin" username OR admin email
            if ((model.Username.Equals(AdminUsername, StringComparison.OrdinalIgnoreCase)
                 || model.Username.Equals("admin@abcretail.co.za", StringComparison.OrdinalIgnoreCase))
                && model.Password == AdminPassword)
            {
                role = "Admin";
                username = AdminUsername;
            }
            else
            {
                // 2. Look up by email (primary identifier)
                var customer = await _tableStorage.GetCustomerByEmailAsync(model.Username);

                if (customer == null || !PasswordHasher.Verify(model.Password, customer.PasswordHash))
                {
                    ModelState.AddModelError(string.Empty,
                        "Invalid email or password. Customers must use their registered email address.");
                    return View(model);
                }

                role = customer.Role;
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
                $"Login: {username} (Role: {role})");
            _logger.LogInformation("Login: {User} as {Role}.", username, role);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return role == "Admin"
                ? RedirectToAction("Index", "AdminProduct")
                : RedirectToAction("Index", "Storefront");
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
                    Role = "Customer",
                    CreatedDate = DateTimeOffset.UtcNow
                };
                await _tableStorage.AddCustomerAsync(customer);

                // Background operations
                await _functions.StoreCustomerAsync(
                    model.FirstName, model.LastName, model.Email, model.PhoneNumber);
                await _functions.ArchiveLogAsync("AUTH",
                    $"New registration: {model.Email} ({model.FirstName} {model.LastName})");

                // ── Auto-login immediately after registration ──
                var claims = new List<Claim>
        {
            new(ClaimTypes.Name,  model.Email),
            new(ClaimTypes.Email, model.Email),
            new(ClaimTypes.Role,  "Customer")
        };
                var principal = new ClaimsPrincipal(
                    new ClaimsIdentity(claims, "CookieAuth"));
                await HttpContext.SignInAsync("CookieAuth", principal);

                _logger.LogInformation("New customer registered and logged in: {Email}.", model.Email);
                TempData["Success"] = $"Welcome, {model.FirstName}! Your account has been created.";
                return RedirectToAction("Index", "Storefront");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering {Email}.", model.Email);
                ModelState.AddModelError(string.Empty,
                    "Could not create your account. Please try again.");
                return View(model);
            }
        }

        // ── POST /Account/Logout ──────────────────────────────────────
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            string name = User.Identity?.Name ?? "Unknown";
            await HttpContext.SignOutAsync("CookieAuth");
            try { await _functions.ArchiveLogAsync("AUTH", $"Logout: {name}"); } catch { }
            return RedirectToAction("Index", "Storefront");
        }

        [HttpGet, ActionName("Logout")]
        public async Task<IActionResult> LogoutGet()
        {
            await HttpContext.SignOutAsync("CookieAuth");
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

        // GET: /Account/Settings
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> Settings()
        {
            if (User.IsInRole("Admin"))
            {
                ViewBag.IsAdmin = true;
                return View(new CustomerProfile
                {
                    FirstName = "System",
                    LastName = "Administrator",
                    Email = "admin (hardcoded)",
                    PhoneNumber = "N/A",
                    Role = "Admin"
                });
            }
            var email = User.Identity?.Name ?? string.Empty;
            var profile = await _tableStorage.GetCustomerByEmailAsync(email);
            if (profile == null) return RedirectToAction(nameof(LogoutGet));
            return View(profile);
        }

        // POST: /Account/UpdateProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> UpdateProfile(CustomerProfile model)
        {
            ModelState.Remove(nameof(CustomerProfile.RowKey));
            ModelState.Remove(nameof(CustomerProfile.PartitionKey));
            ModelState.Remove(nameof(CustomerProfile.ETag));
            ModelState.Remove(nameof(CustomerProfile.Timestamp));
            ModelState.Remove(nameof(CustomerProfile.PasswordHash));
            ModelState.Remove(nameof(CustomerProfile.Role));

            if (!ModelState.IsValid) return View("Settings", model);

            try
            {
                // Re-fetch to preserve PasswordHash and Role — never trust the form for these
                var existing = await _tableStorage.GetCustomerByEmailAsync(model.Email);
                if (existing == null)
                {
                    TempData["Error"] = "Profile not found.";
                    return RedirectToAction(nameof(Settings));
                }
                existing.FirstName = model.FirstName;
                existing.LastName = model.LastName;
                existing.PhoneNumber = model.PhoneNumber;
                await _tableStorage.UpdateCustomerAsync(existing);

                await _functions.ArchiveLogAsync("AUTH",
                    $"Profile updated: {model.Email}");

                TempData["Success"] = "Profile updated successfully.";
                return RedirectToAction(nameof(Settings));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile for {Email}.", model.Email);
                TempData["Error"] = "Could not update profile.";
                return RedirectToAction(nameof(Settings));
            }
        }

        // POST: /Account/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> ChangePassword(
            string currentPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(currentPassword) ||
                string.IsNullOrEmpty(newPassword) ||
                string.IsNullOrEmpty(confirmPassword))
            {
                TempData["Error"] = "All password fields are required.";
                return RedirectToAction(nameof(Settings));
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "New password and confirmation do not match.";
                return RedirectToAction(nameof(Settings));
            }

            if (newPassword.Length < 8)
            {
                TempData["Error"] = "New password must be at least 8 characters.";
                return RedirectToAction(nameof(Settings));
            }

            try
            {
                var email = User.Identity?.Name ?? string.Empty;
                var profile = await _tableStorage.GetCustomerByEmailAsync(email);
                if (profile == null)
                {
                    TempData["Error"] = "Profile not found.";
                    return RedirectToAction(nameof(Settings));
                }

                if (!PasswordHasher.Verify(currentPassword, profile.PasswordHash))
                {
                    TempData["Error"] = "Current password is incorrect.";
                    return RedirectToAction(nameof(Settings));
                }

                profile.PasswordHash = PasswordHasher.Hash(newPassword);
                await _tableStorage.UpdateCustomerAsync(profile);
                await _functions.ArchiveLogAsync("AUTH",
                    $"Password changed for {email}");

                TempData["Success"] = "Password changed successfully.";
                return RedirectToAction(nameof(Settings));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password.");
                TempData["Error"] = "Could not change password.";
                return RedirectToAction(nameof(Settings));
            }
        }
    }
}