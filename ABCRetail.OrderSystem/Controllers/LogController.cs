using ABCRetail.OrderSystem.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class LogController : Controller
    {
        private readonly IFileStorageService _fileStorageService;

        public LogController(IFileStorageService fileStorageService)
        {
            _fileStorageService = fileStorageService;
        }

        // GET: /Log
        public async Task<IActionResult> Index()
        {
            // Retrieves the list of log file names from the Azure File Share
            var logs = await _fileStorageService.ListLogsAsync();
            return View(logs);
        }

        // GET: /Log/Upload
        public IActionResult Upload()
        {
            return View();
        }

        // POST: /Log/Upload
        [HttpPost]
        [ValidateAntiForgeryToken] // Security: Prevents CSRF attacks
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Please select a valid log file to upload.");
                return View();
            }

            // Open the file stream and upload it to the File Share directory
            using (var stream = file.OpenReadStream())
            {
                await _fileStorageService.UploadLogAsync(stream, file.FileName);
            }

            // Redirect back to the log directory view
            return RedirectToAction(nameof(Index));
        }
    }
}