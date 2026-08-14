using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class ImageController : Controller
    {
        private readonly IBlobStorageService _blobStorageService;
        private readonly ILogger<ImageController> _logger;
        private readonly IFunctionBridgeService _functions;

        public ImageController(IBlobStorageService blobStorageService,
                       ILogger<ImageController> logger,
                       IFunctionBridgeService functions)
        {
            _blobStorageService = blobStorageService;
            _logger = logger;
            _functions = functions;
        }

        // GET: /Image  — Read
        public async Task<IActionResult> Index()
        {
            try
            {
                var images = await _blobStorageService.GetAllImagesAsync();
                return View(images);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading images from Blob Storage.");
                TempData["Error"] = "Could not load images from Azure.";
                return View(new List<ProductImage>());
            }
        }

        // GET: /Image/Upload  — Create form
        [Authorize(Roles = "Admin")]
        public IActionResult Upload() => View();

        // POST: /Image/Upload  — Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Please select a valid image file.");
                return View();
            }
            try
            {
                using var stream = file.OpenReadStream();
                await _blobStorageService.UploadImageAsync(stream, file.FileName);
                file.OpenReadStream().Seek(0, SeekOrigin.Begin);
                await _functions.UploadMediaAsync(file.OpenReadStream(), file.FileName);
                await _functions.ArchiveLogAsync("PRODUCT",
                    $"Product image uploaded: {file.FileName} ({file.Length / 1024} KB)");
                TempData["Success"] = $"{file.FileName} uploaded successfully.";
                await _functions.ArchiveLogAsync("MEDIA",
                $"Image uploaded: {file.FileName} ({file.Length / 1024} KB) by {User.Identity?.Name}");
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading image {FileName}.", file.FileName);
                ModelState.AddModelError("", "Upload failed. Please try again.");
                return View();
            }
        }

        // GET: /Image/Download?fileName=xbox.jpg  — Read (download)
        public async Task<IActionResult> Download(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return NotFound();
            try
            {
                // Re-generate a SAS URL and redirect the browser to it
                // The browser handles the file download directly from Azure
                var images = await _blobStorageService.GetAllImagesAsync();
                var image = images.FirstOrDefault(i => i.Name == fileName);
                if (image == null) return NotFound();
                return Redirect(image.SasUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading image {FileName}.", fileName);
                TempData["Error"] = "Could not download the image.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Image/Delete  — Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string fileName)
        {
            try
            {
                await _blobStorageService.DeleteImageAsync(fileName);
                TempData["Success"] = $"{fileName} deleted.";
                await _functions.ArchiveLogAsync("MEDIA",
                $"Image deleted: {fileName} by {User.Identity?.Name}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting image {FileName}.", fileName);
                TempData["Error"] = "Could not delete the image.";
            }
            return RedirectToAction(nameof(Index));
        }

        
    }
}