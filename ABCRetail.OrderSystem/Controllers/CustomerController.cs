// Controllers/CustomerController.cs
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ABCRetail.OrderSystem.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ITableStorageService _tableStorageService;
        private readonly ILogger<CustomerController> _logger;
        private readonly IFunctionBridgeService _functions;

        public CustomerController(ITableStorageService tableStorageService,
                          ILogger<CustomerController> logger,
                          IFunctionBridgeService functions)
        {
            _tableStorageService = tableStorageService;
            _logger = logger;
            _functions = functions;
        }

        // GET: /Customer
        public async Task<IActionResult> Index()
        {
            try
            {
                var customers = await _tableStorageService.GetAllCustomersAsync();
                return View(customers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving customers from Azure Table Storage.");
                TempData["Error"] = "Could not load customers from Azure. Please try again.";
                return View(new List<CustomerProfile>());
            }
        }

        // GET: /Customer/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create() => View();

        // POST: /Customer/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]   // ← add this line
        public async Task<IActionResult> Create(CustomerProfile customer)
        {
            // ── Key fix: ITableEntity fields (RowKey, PartitionKey, ETag, Timestamp)
            // are never included in the HTML form, so the model binder sets them to
            // their defaults. We must remove them from ModelState BEFORE calling
            // IsValid, otherwise ASP.NET may fail validation on them.
            ModelState.Remove(nameof(CustomerProfile.RowKey));
            ModelState.Remove(nameof(CustomerProfile.PartitionKey));
            ModelState.Remove(nameof(CustomerProfile.ETag));
            ModelState.Remove(nameof(CustomerProfile.Timestamp));

            if (!ModelState.IsValid)
            {
                // Return the form with inline validation messages
                return View(customer);
            }

            try
            {
                // Assign Azure Table entity keys before saving
                customer.RowKey = Guid.NewGuid().ToString();
                customer.PartitionKey = "RetailCustomer";

                customer.CreatedDate = DateTimeOffset.UtcNow;
                await _tableStorageService.AddCustomerAsync(customer);
                await _functions.StoreCustomerAsync(
                customer.FirstName, customer.LastName, customer.Email, customer.PhoneNumber);
                await _functions.ArchiveLogAsync("CUSTOMER",
                    $"New customer added: {customer.FirstName} {customer.LastName} ({customer.Email})");

                _logger.LogInformation(
                    "Customer {FirstName} {LastName} ({Email}) saved to Azure Tables.",
                    customer.FirstName, customer.LastName, customer.Email);

                TempData["Success"] =
                    $"{customer.FirstName} {customer.LastName} was added successfully.";
                await _functions.ArchiveLogAsync("CUSTOMER",
    $"Customer added: {customer.FirstName} {customer.LastName} ({customer.Email}) by admin");

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to save customer {FirstName} {LastName} to Azure Table Storage.",
                    customer.FirstName, customer.LastName);

                ModelState.AddModelError(string.Empty,
                    "Could not save the customer to Azure Table Storage. " +
                    "Please check your connection and try again.");

                return View(customer);
            }
        }

        // GET: /Customer/Edit/{id}
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var customer = await _tableStorageService.GetCustomerAsync("RetailCustomer", id);
            if (customer == null) return NotFound();
            return View(customer);
        }

        // POST: /Customer/Edit
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(CustomerProfile customer)
        {
            ModelState.Remove(nameof(CustomerProfile.ETag));
            ModelState.Remove(nameof(CustomerProfile.Timestamp));
            ModelState.Remove(nameof(CustomerProfile.PasswordHash));
            ModelState.Remove(nameof(CustomerProfile.Role));
            ModelState.Remove(nameof(CustomerProfile.CreatedDate));

            if (!ModelState.IsValid) return View(customer);

            try
            {
                // Re-fetch the real record so PasswordHash/Role/CreatedDate survive the edit
                var existing = await _tableStorageService.GetCustomerAsync("RetailCustomer", customer.RowKey);
                if (existing == null)
                {
                    TempData["Error"] = "Customer not found.";
                    return RedirectToAction(nameof(Index));
                }

                existing.FirstName = customer.FirstName;
                existing.LastName = customer.LastName;
                existing.Email = customer.Email;
                existing.PhoneNumber = customer.PhoneNumber;

                await _tableStorageService.UpdateCustomerAsync(existing);
                TempData["Success"] = $"{existing.FirstName} {existing.LastName} updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating customer {RowKey}.", customer.RowKey);
                ModelState.AddModelError(string.Empty, "Could not update the customer. Please try again.");
                return View(customer);
            }
        }

        // POST: /Customer/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _tableStorageService.DeleteCustomerAsync("RetailCustomer", id);
                TempData["Success"] = "Customer deleted successfully.";
                await _functions.ArchiveLogAsync("CUSTOMER",
    $"Customer deleted: {id} by admin {User.Identity?.Name}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting customer {RowKey}.", id);
                TempData["Error"] = "Could not delete the customer.";
            }
            return RedirectToAction(nameof(Index));
        }

        
    }
}