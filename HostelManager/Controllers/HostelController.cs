using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Manages hostels for the currently logged-in Owner only (BR18, BR20, BR21).
[Authorize(Roles = "Owner")]
public class HostelController : Controller
{
    private readonly HostelDbContext _context;
    private readonly IWebHostEnvironment _env;

    public HostelController(HostelDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // Gets the logged-in owner's Identity UserId from the login cookie (Rule 4.14).
    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // Allowed extensions and max file size (5 MB) for hostel photos.
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const int MaxHostelImages = 6;

    // Extracts non-empty uploaded files from the request.
    private static List<IFormFile> GetNonEmptyFiles(List<IFormFile>? images)
    {
        var files = new List<IFormFile>();
        if (images == null)
        {
            return files;
        }

        foreach (IFormFile file in images)
        {
            if (file != null && file.Length > 0)
            {
                files.Add(file);
            }
        }

        return files;
    }

    // Checks actual file header bytes (magic numbers) so renamed non-image files are rejected.
    private static bool HasValidImageSignature(IFormFile file, string extension)
    {
        if (file.Length < 12)
        {
            return false;
        }

        byte[] header = new byte[12];
        using (Stream stream = file.OpenReadStream())
        {
            int read = stream.Read(header, 0, header.Length);
            if (read < 4)
            {
                return false;
            }
        }

        if (extension == ".jpg" || extension == ".jpeg")
        {
            return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        if (extension == ".png")
        {
            return header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        }

        if (extension == ".webp")
        {
            // RIFF....WEBP
            return header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
        }

        return false;
    }

    // Joins selected facility checkboxes into a comma-separated string stored in Hostel.Amenities.
    private static string? BuildFacilitiesText(List<string>? selectedFacilities)
    {
        if (selectedFacilities == null || selectedFacilities.Count == 0)
        {
            return null;
        }

        var cleaned = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string item in selectedFacilities)
        {
            string trimmed = item?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(trimmed) && seen.Add(trimmed))
            {
                cleaned.Add(trimmed);
            }
        }

        if (cleaned.Count == 0)
        {
            return null;
        }

        string joined = string.Join(", ", cleaned);
        return joined.Length <= 500 ? joined : joined.Substring(0, 500);
    }

    // Splits stored comma-separated Hostel.Amenities back into selected checkbox values.
    private static List<string> ParseFacilitiesList(string? amenities)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(amenities))
        {
            return result;
        }

        foreach (string item in amenities.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string trimmed = item.Trim();
            if (!string.IsNullOrEmpty(trimmed))
            {
                result.Add(trimmed);
            }
        }

        return result;
    }

    // Validates uploaded hostel photos (.jpg, .jpeg, .png, .webp, max 5 MB each) and actual file content.
    private static string? ValidateHostelImages(List<IFormFile> files, int existingCount, bool requireAtLeastOne)
    {
        if (existingCount + files.Count == 0 && requireAtLeastOne)
        {
            return "Please upload at least 1 hostel photo (up to 6 allowed).";
        }

        if (existingCount + files.Count > MaxHostelImages)
        {
            return $"You can upload at most {MaxHostelImages} photos per hostel.";
        }

        foreach (IFormFile file in files)
        {
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(extension))
            {
                return $"\"{file.FileName}\" is not supported. Only JPG, JPEG, PNG, and WEBP images are allowed.";
            }

            if (file.Length > MaxImageBytes)
            {
                return $"\"{file.FileName}\" is larger than 5 MB. Please choose a smaller image.";
            }

            if (!HasValidImageSignature(file, extension))
            {
                return $"\"{file.FileName}\" is not a valid image file. Please upload a real JPG, PNG, or WEBP photo.";
            }
        }

        return null;
    }

    // Saves validated hostel photos to wwwroot/uploads/hostels with GUID names and returns the created HostelImage entities.
    private List<HostelImage> SaveHostelImages(List<IFormFile> files, Hostel hostel, int startingOrder, out string? saveError)
    {
        saveError = null;
        var createdImages = new List<HostelImage>();
        if (files.Count == 0)
        {
            return createdImages;
        }

        string folder = Path.Combine(_env.WebRootPath, "uploads", "hostels");

        try
        {
            Directory.CreateDirectory(folder);

            int nextOrder = startingOrder;
            foreach (IFormFile file in files)
            {
                string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                // Store ONLY the GUID file name, never a folder path (Rule 12.5, BR37).
                string fileName = Guid.NewGuid().ToString() + extension;
                string fullPath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                var imgEntity = new HostelImage
                {
                    ImagePath = fileName,
                    DisplayOrder = nextOrder,
                    UploadedAt = DateTime.UtcNow
                };

                createdImages.Add(imgEntity);
                hostel.Images.Add(imgEntity);
                nextOrder++;
            }
        }
        catch (Exception)
        {
            foreach (HostelImage img in createdImages)
            {
                DeleteHostelImageFile(img.ImagePath);
            }
            createdImages.Clear();
            saveError = "Could not save the uploaded hostel photo(s) on the server. Please try again.";
        }

        return createdImages;
    }

    // Deletes one hostel photo file from wwwroot/uploads/hostels safely using Path.GetFileName.
    private void DeleteHostelImageFile(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        string safeFileName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            return;
        }

        string fullPath = Path.Combine(_env.WebRootPath, "uploads", "hostels", safeFileName);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    // GET: /Hostel
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetOwnerId();

        // Only load hostels that belong to this owner (BR20).
        // Include Rooms->Beds and count active HostelMemberships (BR5).
        List<Hostel> hostels = _context.Hostels
            .Include(h => h.Images)
            .Include(h => h.Rooms)
            .ThenInclude(r => r.Beds)
            .Where(h => h.OwnerId == ownerId)
            .OrderBy(h => h.Name)
            .ToList();

        var activeCountsByHostel = _context.HostelMemberships
            .Where(m => m.Hostel!.OwnerId == ownerId && m.Status == MembershipStatus.Active)
            .GroupBy(m => m.HostelId)
            .Select(g => new { HostelId = g.Key, Count = g.Count() })
            .ToDictionary(x => x.HostelId, x => x.Count);

        var model = new List<HostelListViewModel>();
        foreach (Hostel hostel in hostels)
        {
            string? coverFile = hostel.Images
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Id)
                .Select(i => i.ImagePath)
                .FirstOrDefault();

            model.Add(new HostelListViewModel
            {
                Id = hostel.Id,
                Name = hostel.Name,
                Address = hostel.Address,
                WardenName = hostel.WardenName,
                HostelType = hostel.HostelType,
                CoverImageFileName = coverFile,
                RoomCount = hostel.Rooms.Count(),
                BedCount = hostel.Rooms.Sum(r => r.Beds.Count()),
                ActiveResidentCount = activeCountsByHostel.TryGetValue(hostel.Id, out int count) ? count : 0
            });
        }

        return View(model);
    }

    // GET: /Hostel/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new HostelViewModel());
    }

    // POST: /Hostel/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(HostelViewModel model, List<IFormFile>? images, int mainImageIndex = 0)
    {
        if (!HostelViewModel.HostelTypeOptions.Contains(model.HostelType))
        {
            ModelState.AddModelError(nameof(model.HostelType), "Please select a valid hostel type.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string ownerId = GetOwnerId();
        string name = model.Name.Trim();

        // Hostel names must be unique per owner (BR23).
        bool duplicateExists = _context.Hostels
            .Any(h => h.OwnerId == ownerId && h.Name == name);

        if (duplicateExists)
        {
            ModelState.AddModelError(nameof(model.Name), "You already have a hostel with this name.");
            return View(model);
        }

        List<IFormFile> nonEmptyFiles = GetNonEmptyFiles(images);
        string? imageError = ValidateHostelImages(nonEmptyFiles, existingCount: 0, requireAtLeastOne: true);
        if (imageError != null)
        {
            ModelState.AddModelError("images", imageError);
            TempData["Error"] = imageError;
            return View(model);
        }

        var hostel = new Hostel
        {
            OwnerId = ownerId, // Always set on the server, never from the form.
            Name = name,
            Address = model.Address.Trim(),
            WardenName = model.WardenName.Trim(),
            HostelType = model.HostelType.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Amenities = BuildFacilitiesText(model.SelectedFacilities),
            HouseRules = string.IsNullOrWhiteSpace(model.HouseRules) ? null : model.HouseRules.Trim()
        };

        List<HostelImage> savedImages = SaveHostelImages(nonEmptyFiles, hostel, startingOrder: 1, out string? saveError);
        if (saveError != null)
        {
            ModelState.AddModelError("images", saveError);
            TempData["Error"] = saveError;
            return View(model);
        }

        // Assign DisplayOrder = 1 to the selected Main Photo, and 2..N to the rest.
        int safeMainIndex = (mainImageIndex >= 0 && mainImageIndex < savedImages.Count) ? mainImageIndex : 0;
        int order = 2;
        for (int i = 0; i < savedImages.Count; i++)
        {
            if (i == safeMainIndex)
            {
                savedImages[i].DisplayOrder = 1;
            }
            else
            {
                savedImages[i].DisplayOrder = order;
                order++;
            }
        }

        try
        {
            _context.Hostels.Add(hostel);
            _context.SaveChanges();
        }
        catch (Exception)
        {
            foreach (HostelImage img in savedImages)
            {
                DeleteHostelImageFile(img.ImagePath);
            }
            ModelState.AddModelError(string.Empty, "Could not save the hostel to the database. Please try again.");
            return View(model);
        }

        TempData["Success"] = $"Hostel \"{hostel.Name}\" was created.";
        return RedirectToAction("Index");
    }

    // GET: /Hostel/Edit/5
    [HttpGet]
    public IActionResult Edit(int id)
    {
        string ownerId = GetOwnerId();

        // Load with ownership check (BR21) and include current photos.
        Hostel? hostel = _context.Hostels
            .Include(h => h.Images)
            .FirstOrDefault(h => h.OwnerId == ownerId && h.Id == id);

        if (hostel == null)
        {
            return NotFound();
        }

        ViewBag.CurrentImages = hostel.Images
            .OrderBy(i => i.DisplayOrder)
            .ThenBy(i => i.Id)
            .ToList();

        var model = new HostelViewModel
        {
            Id = hostel.Id,
            Name = hostel.Name,
            Address = hostel.Address,
            WardenName = hostel.WardenName,
            HostelType = hostel.HostelType ?? string.Empty,
            Description = hostel.Description,
            Amenities = hostel.Amenities,
            SelectedFacilities = ParseFacilitiesList(hostel.Amenities),
            HouseRules = hostel.HouseRules
        };

        return View(model);
    }

    // POST: /Hostel/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, HostelViewModel model, List<IFormFile>? images, List<int>? deleteImageIds, string? mainImageTarget)
    {
        string ownerId = GetOwnerId();

        Hostel? hostel = _context.Hostels
            .Include(h => h.Images)
            .FirstOrDefault(h => h.OwnerId == ownerId && h.Id == id);

        if (hostel == null)
        {
            return NotFound();
        }

        ViewBag.CurrentImages = hostel.Images
            .OrderBy(i => i.DisplayOrder)
            .ThenBy(i => i.Id)
            .ToList();

        if (!HostelViewModel.HostelTypeOptions.Contains(model.HostelType))
        {
            ModelState.AddModelError(nameof(model.HostelType), "Please select a valid hostel type.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string name = model.Name.Trim();

        // Check duplicate name among this owner's other hostels (BR23).
        bool duplicateExists = _context.Hostels
            .Any(h => h.OwnerId == ownerId && h.Id != id && h.Name == name);

        if (duplicateExists)
        {
            ModelState.AddModelError(nameof(model.Name), "You already have a hostel with this name.");
            return View(model);
        }

        // Only allow deleting images that belong to THIS owner's hostel (BR21).
        var deleteIdSet = deleteImageIds != null ? new HashSet<int>(deleteImageIds) : new HashSet<int>();
        List<HostelImage> imagesToDelete = hostel.Images
            .Where(i => deleteIdSet.Contains(i.Id))
            .ToList();

        List<HostelImage> remainingExisting = hostel.Images
            .Where(i => !deleteIdSet.Contains(i.Id))
            .OrderBy(i => i.DisplayOrder)
            .ThenBy(i => i.Id)
            .ToList();

        List<IFormFile> nonEmptyFiles = GetNonEmptyFiles(images);

        string? imageError = ValidateHostelImages(nonEmptyFiles, remainingExisting.Count, requireAtLeastOne: true);
        if (imageError != null)
        {
            ModelState.AddModelError("images", imageError);
            TempData["Error"] = imageError;
            return View(model);
        }

        List<HostelImage> newlySavedImages = SaveHostelImages(nonEmptyFiles, hostel, startingOrder: 100, out string? saveError);
        if (saveError != null)
        {
            ModelState.AddModelError("images", saveError);
            TempData["Error"] = saveError;
            return View(model);
        }

        List<string> filesToDeleteAfterSave = imagesToDelete.Select(i => i.ImagePath).ToList();

        if (imagesToDelete.Count > 0)
        {
            _context.HostelImages.RemoveRange(imagesToDelete);
        }

        // Determine which image is the Main Photo (DisplayOrder = 1) and order the rest 2..N.
        HostelImage? chosenMain = null;
        if (!string.IsNullOrWhiteSpace(mainImageTarget))
        {
            if (mainImageTarget.StartsWith("existing:") && int.TryParse(mainImageTarget.Substring("existing:".Length), out int existingId))
            {
                chosenMain = remainingExisting.FirstOrDefault(i => i.Id == existingId);
            }
            else if (mainImageTarget.StartsWith("new:") && int.TryParse(mainImageTarget.Substring("new:".Length), out int newIdx))
            {
                if (newIdx >= 0 && newIdx < newlySavedImages.Count)
                {
                    chosenMain = newlySavedImages[newIdx];
                }
            }
        }

        var orderedAll = new List<HostelImage>();
        orderedAll.AddRange(remainingExisting);
        orderedAll.AddRange(newlySavedImages);

        if (chosenMain == null && orderedAll.Count > 0)
        {
            chosenMain = orderedAll[0];
        }

        int nextOrder = 2;
        foreach (HostelImage img in orderedAll)
        {
            if (img == chosenMain)
            {
                img.DisplayOrder = 1;
            }
            else
            {
                img.DisplayOrder = nextOrder;
                nextOrder++;
            }
        }

        hostel.Name = name;
        hostel.Address = model.Address.Trim();
        hostel.WardenName = model.WardenName.Trim();
        hostel.HostelType = model.HostelType.Trim();
        hostel.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        hostel.Amenities = BuildFacilitiesText(model.SelectedFacilities);
        hostel.HouseRules = string.IsNullOrWhiteSpace(model.HouseRules) ? null : model.HouseRules.Trim();

        try
        {
            _context.SaveChanges();
        }
        catch (Exception)
        {
            // Keep DB and disk consistent: remove only newly uploaded files if SaveChanges fails.
            foreach (HostelImage img in newlySavedImages)
            {
                DeleteHostelImageFile(img.ImagePath);
            }
            ModelState.AddModelError(string.Empty, "Could not update the hostel in the database. Please try again.");
            return View(model);
        }

        // Delete removed physical files only AFTER database commit succeeds.
        foreach (string fileName in filesToDeleteAfterSave)
        {
            DeleteHostelImageFile(fileName);
        }

        TempData["Success"] = $"Hostel \"{hostel.Name}\" was updated.";
        return RedirectToAction("Index");
    }

    // POST: /Hostel/DeleteImage/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteImage(int id)
    {
        string ownerId = GetOwnerId();

        // Load image together with its Hostel and verify ownership (BR21).
        HostelImage? image = _context.HostelImages
            .Include(i => i.Hostel)
            .FirstOrDefault(i => i.Id == id && i.Hostel!.OwnerId == ownerId);

        if (image == null)
        {
            return NotFound();
        }

        int hostelId = image.HostelId;
        string fileName = image.ImagePath;

        _context.HostelImages.Remove(image);
        _context.SaveChanges();

        DeleteHostelImageFile(fileName);

        TempData["Success"] = "Photo deleted.";
        return RedirectToAction("Edit", new { id = hostelId });
    }

    // GET: /Hostel/Delete/5
    [HttpGet]
    public IActionResult Delete(int id)
    {
        string ownerId = GetOwnerId();

        Hostel? hostel = _context.Hostels
            .FirstOrDefault(h => h.OwnerId == ownerId && h.Id == id);

        if (hostel == null)
        {
            return NotFound();
        }

        return View(hostel);
    }

    // POST: /Hostel/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        string ownerId = GetOwnerId();

        Hostel? hostel = _context.Hostels
            .Include(h => h.Images)
            .FirstOrDefault(h => h.OwnerId == ownerId && h.Id == id);

        if (hostel == null)
        {
            return NotFound();
        }

        // BR6: A hostel that has rooms or any student (even one who left) cannot be deleted.
        bool hasRooms = _context.Rooms.Any(r => r.HostelId == hostel.Id);
        if (hasRooms)
        {
            TempData["Error"] = "Cannot delete this hostel because it still has rooms. Delete its rooms first.";
            return RedirectToAction("Index");
        }

        bool hasMemberships = _context.HostelMemberships.Any(m => m.HostelId == hostel.Id);
        if (hasMemberships)
        {
            TempData["Error"] = "Cannot delete this hostel because it has resident membership records.";
            return RedirectToAction("Index");
        }

        try
        {
            List<string> filesToDelete = hostel.Images.Select(i => i.ImagePath).ToList();
            _context.Hostels.Remove(hostel);
            _context.SaveChanges();

            // Delete photo files from disk after the hostel is removed (BR37).
            foreach (string fileName in filesToDelete)
            {
                DeleteHostelImageFile(fileName);
            }

            TempData["Success"] = $"Hostel \"{hostel.Name}\" was deleted.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "This hostel cannot be deleted because it has related records.";
        }

        return RedirectToAction("Index");
    }
}
