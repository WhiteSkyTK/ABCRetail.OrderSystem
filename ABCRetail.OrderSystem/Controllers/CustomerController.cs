// Controllers/CustomerController.cs
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ITableStorageService _tableStorageService;
        private readonly ILogger<CustomerController> _logger;

        public CustomerController(
            ITableStorageService tableStorageService,
            ILogger<CustomerController> logger)
        {
            _tableStorageService = tableStorageService;
            _logger = logger;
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
        public IActionResult Create() => View();

        // POST: /Customer/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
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

                await _tableStorageService.AddCustomerAsync(customer);

                _logger.LogInformation(
                    "Customer {FirstName} {LastName} ({Email}) saved to Azure Tables.",
                    customer.FirstName, customer.LastName, customer.Email);

                TempData["Success"] =
                    $"{customer.FirstName} {customer.LastName} was added successfully.";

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
    }
}