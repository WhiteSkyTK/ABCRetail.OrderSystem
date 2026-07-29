using System.Security.Claims;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class AccountController : Controller
    {
        // WIP: hardcoded credentials — replace with Azure Table user lookup in Part 2
        private static readonly Dictionary<string, (string Password, string Role)> Users = new()
        {
            { "admin", ("Admin@2026", "Admin") },
            { "user",  ("User@2026",  "User")  }
        };

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            if (Users.TryGetValue(model.Username.ToLower(), out var userData)
                && userData.Password == model.Password)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, model.Username),
                    new Claim(ClaimTypes.Role, userData.Role)
                };
                var principal = new ClaimsPrincipal(
                    new ClaimsIdentity(claims, "CookieAuth"));

                await HttpContext.SignInAsync("CookieAuth", principal);

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Login");
        }

        // GET: /Account/AccessDenied
        public IActionResult AccessDenied() => View();
    }
}