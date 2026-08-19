using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.OrderSystem.Controllers
{
    public class ImageController : Controller
    {
        private readonly IBlobStorageService _blobService;
        private readonly IFunctionBridgeService _functions;
        private readonly ILogger<ImageController> _logger;

        public ImageController(
            IBlobStorageService blobService,
            IFunctionBridgeService functions,
            ILogger<ImageController> logger)
        {
            _blobService = blobService;
            _functions = functions;
            _logger = logger;
        }

        // GET: /Image — full gallery list with CRUD
        public async Task<IActionResult> Index()
        {
            try
            {
                var images = await _blobService.GetAllImagesAsync();
                return View(images);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading gallery.");
                TempData["Error"] = "Could not load images from Azure.";
                return View(new List<ProductImage>());
            }
        }

        // GET: /Image/Upload
        [Authorize(Roles = "Admin")]
        public IActionResult Upload() => View();

        // POST: /Image/Upload
        [HttpPost, ValidateAntiForgeryToken]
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
                await _blobService.UploadImageAsync(stream, file.FileName);

                // Secondary: call Azure Function
                file.OpenReadStream().Seek(0, SeekOrigin.Begin);
                await _functions.UploadMediaAsync(file.OpenReadStream(), file.FileName);
                await _functions.ArchiveLogAsync("MEDIA",
                    $"Image uploaded: {file.FileName} ({file.Length / 1024}KB) by {User.Identity?.Name}");

                TempData["Success"] = $"{file.FileName} uploaded to gallery.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading {FileName}.", file.FileName);
                ModelState.AddModelError("", "Upload failed. Please try again.");
                return View();
            }
        }

        // GET: /Image/Download?fileName=xbox.jpg
        public async Task<IActionResult> Download(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return NotFound();
            try
            {
                var images = await _blobService.GetAllImagesAsync();
                var image = images.FirstOrDefault(i => i.Name == fileName);
                if (image == null) return NotFound();
                return Redirect(image.SasUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading {FileName}.", fileName);
                TempData["Error"] = "Could not download the image.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: /Image/Rename?fileName=xbox.jpg — rename/replace
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Rename(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return NotFound();
            ViewBag.FileName = fileName;
            var images = await _blobService.GetAllImagesAsync();
            ViewBag.ImageUrl = images.FirstOrDefault(i => i.Name == fileName)?.SasUrl ?? "";
            return View();
        }

        // POST: /Image/Rename — copy with new name, delete old
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Rename(string oldFileName, IFormFile? newFile, string? newName)
        {
            try
            {
                if (newFile != null && newFile.Length > 0)
                {
                    // Replace with new image file
                    await _blobService.DeleteImageAsync(oldFileName);
                    using var stream = newFile.OpenReadStream();
                    string saveName = string.IsNullOrEmpty(newName)
                        ? newFile.FileName
                        : newName.Trim();
                    await _blobService.UploadImageAsync(stream, saveName);
                    await _functions.ArchiveLogAsync("MEDIA",
                        $"Image replaced: {oldFileName} → {saveName} by {User.Identity?.Name}");
                    TempData["Success"] = $"Image replaced with {saveName}.";
                }
                else if (!string.IsNullOrEmpty(newName) && newName != oldFileName)
                {
                    TempData["Error"] =
                        "To rename, upload a new file. " +
                        "Azure Blobs cannot be renamed without re-uploading.";
                }
                else
                {
                    TempData["Error"] = "No changes made.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error renaming {FileName}.", oldFileName);
                TempData["Error"] = "Operation failed.";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /Image/Delete
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string fileName)
        {
            try
            {
                await _blobService.DeleteImageAsync(fileName);
                await _functions.ArchiveLogAsync("MEDIA",
                    $"Image deleted: {fileName} by {User.Identity?.Name}");
                TempData["Success"] = $"{fileName} deleted from gallery.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting {FileName}.", fileName);
                TempData["Error"] = "Could not delete the image.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Image/GetAll — JSON endpoint for product image picker
        public async Task<IActionResult> GetAll()
        {
            var images = await _blobService.GetAllImagesAsync();
            return Json(images.Select(i => new { i.Name, i.SasUrl }));
        }
    }
}