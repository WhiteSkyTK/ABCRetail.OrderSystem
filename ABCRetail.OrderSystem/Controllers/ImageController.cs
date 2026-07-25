using ABCRetail.OrderSystem.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class ImageController : Controller
    {
        private readonly IBlobStorageService _blobStorageService;

        public ImageController(IBlobStorageService blobStorageService)
        {
            _blobStorageService = blobStorageService;
        }

        // GET: /Image
        public async Task<IActionResult> Index()
        {
            // Retrieves the list of image URLs from Azure Blob Storage
            var imageUrls = await _blobStorageService.GetAllImagesAsync();
            return View(imageUrls);
        }

        // GET: /Image/Upload
        public IActionResult Upload()
        {
            return View();
        }

        // POST: /Image/Upload
        [HttpPost]
        [ValidateAntiForgeryToken] // Security: Prevents CSRF attacks
        public async Task<IActionResult> Upload(IFormFile file)
        {
            // Validate that a file was actually selected and isn't empty
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Please select a valid image file to upload.");
                return View();
            }

            // Open the file stream and pass it to our Azure service
            using (var stream = file.OpenReadStream())
            {
                await _blobStorageService.UploadImageAsync(stream, file.FileName);
            }

            // Redirect back to the gallery view
            return RedirectToAction(nameof(Index));
        }
    }
}