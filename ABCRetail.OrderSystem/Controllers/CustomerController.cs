using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ITableStorageService _tableStorageService;

        // Dependency Injection connects the interface to your concrete service
        public CustomerController(ITableStorageService tableStorageService)
        {
            _tableStorageService = tableStorageService;
        }

        // GET: /Customer
        public async Task<IActionResult> Index()
        {
            var customers = await _tableStorageService.GetAllCustomersAsync();
            return View(customers);
        }

        // GET: /Customer/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Customer/Create
        [HttpPost]
        [ValidateAntiForgeryToken] // Security: Prevents CSRF attacks
        public async Task<IActionResult> Create(CustomerProfile customer)
        {
            if (ModelState.IsValid)
            {
                // Assign a unique identifier for the RowKey before saving
                customer.RowKey = Guid.NewGuid().ToString();

                await _tableStorageService.AddCustomerAsync(customer);

                // Redirect back to the list after a successful save
                return RedirectToAction(nameof(Index));
            }

            // If validation fails, return the form with the user's data and error messages
            return View(customer);
        }
    }
}