using ABCRetail.OrderSystem.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IO.Compression;

namespace ABCRetail.OrderSystem.Controllers
{
    public class LogController : Controller
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<LogController> _logger;
        private readonly IFunctionBridgeService _functions;

        public LogController(IFileStorageService fileStorageService,
                     ILogger<LogController> logger,
                     IFunctionBridgeService functions)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
            _functions = functions;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var logs = await _fileStorageService.ListLogsAsync();
                return View(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading logs.");
                TempData["Error"] = "Could not load log files from Azure.";
                return View(new List<string>());
            }
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Upload() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Please select a valid log file.");
                return View();
            }
            try
            {
                using var stream = file.OpenReadStream();
                await _fileStorageService.UploadLogAsync(stream, file.FileName);
                // In Upload POST, after UploadLogAsync succeeds:
                await _functions.ArchiveLogAsync("LOG_UPLOAD",
                    $"Log file uploaded by admin: {file.FileName} ({file.Length / 1024} KB)");
                TempData["Success"] = $"{file.FileName} uploaded successfully.";
                await _functions.ArchiveLogAsync("FILE",
    $"Log file uploaded: {file.FileName} by {User.Identity?.Name}");
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading log {FileName}.", file.FileName);
                ModelState.AddModelError("", "Upload failed. Please try again.");
                return View();
            }
        }

        public async Task<IActionResult> Download(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return NotFound();
            try
            {
                var stream = await _fileStorageService.DownloadLogAsync(fileName);
                return File(stream, "application/octet-stream", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading log {FileName}.", fileName);
                TempData["Error"] = "Could not download the log file.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string fileName)
        {
            try
            {
                await _fileStorageService.DeleteLogAsync(fileName);
                TempData["Success"] = $"{fileName} deleted.";
                await _functions.ArchiveLogAsync("FILE",
    $"Log file deleted: {fileName} by {User.Identity?.Name}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting log {FileName}.", fileName);
                TempData["Error"] = "Could not delete the log file.";
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> DownloadAll()
        {
            try
            {
                var logs = await _fileStorageService.ListLogsAsync();
                if (!logs.Any()) { TempData["Error"] = "No logs to download."; return RedirectToAction(nameof(Index)); }

                using var zip = new System.IO.Compression.ZipArchive(
                    Response.BodyWriter.AsStream(leaveOpen: true),
                    System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true);

                Response.ContentType = "application/zip";
                Response.Headers.Add("Content-Disposition", "attachment; filename=ABCRetail_Logs.zip");

                foreach (var name in logs)
                {
                    try
                    {
                        var entry = zip.CreateEntry(name);
                        var stream = await _fileStorageService.DownloadLogAsync(name);
                        using var entryStream = entry.Open();
                        await stream.CopyToAsync(entryStream);
                    }
                    catch { /* skip unreadable files */ }
                }
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading all logs.");
                TempData["Error"] = "Could not download logs.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Log/AddEntry
        [HttpPost, ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddEntry(string category, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                TempData["Error"] = "Message cannot be empty.";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                await _fileStorageService.AppendLogAsync(
                    string.IsNullOrEmpty(category) ? "MANUAL" : category.ToUpper(),
                    message);
                TempData["Success"] = "Log entry added.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding manual log entry.");
                TempData["Error"] = "Could not add log entry.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}