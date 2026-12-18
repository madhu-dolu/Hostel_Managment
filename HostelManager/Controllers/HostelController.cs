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

    // Validates up to 6 photos per hostel (.jpg, .jpeg, .png, max 5 MB each) and saves them to wwwroot/uploads/hostels.
    private string? ValidateAndSaveHostelImages(List<IFormFile>? images, Hostel hostel)
    {
        if (images == null || images.Count == 0)
        {
            return null;
        }

        // Filter out empty file inputs.
        var nonEmptyFiles = new List<IFormFile>();
        foreach (IFormFile file in images)
        {
            if (file.Length > 0)
            {
                nonEmptyFiles.Add(file);
            }
        }

        if (nonEmptyFiles.Count == 0)
        {
            return null;
        }

        // BR37: Maximum 6 photos per hostel in total.
        if (hostel.Images.Count + nonEmptyFiles.Count > 6)
        {
            return "You can upload at most 6 photos per hostel.";
        }

        string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };

        // Validate every file before writing any of them to disk.
        foreach (IFormFile file in nonEmptyFiles)
        {
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                return "Only .jpg, .jpeg, and .png photos are allowed.";
            }

            if (file.Length > 5 * 1024 * 1024)
            {
                return "Each hostel photo must be 5 MB or smaller.";
            }
        }

        string folder = Path.Combine(_env.WebRootPath, "uploads", "hostels");
        Directory.CreateDirectory(folder);

        int nextOrder = 1;
        if (hostel.Images.Count > 0)
        {
            nextOrder = hostel.Images.Max(i => i.DisplayOrder) + 1;
        }

        foreach (IFormFile file in nonEmptyFiles)
        {
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            // Store ONLY the GUID file name, never a folder path (Rule 12.5, BR37).
            string fileName = Guid.NewGuid().ToString() + extension;
            string fullPath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            hostel.Images.Add(new HostelImage
            {
                ImagePath = fileName,
                DisplayOrder = nextOrder,
                UploadedAt = DateTime.UtcNow
            });
            nextOrder++;
        }

        return null;
    }

    // Deletes one hostel photo file from wwwroot/uploads/hostels if it exists.
    private void DeleteHostelImageFile(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        string fullPath = Path.Combine(_env.WebRootPath, "uploads", "hostels", fileName);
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
        // Include Rooms->Beds and Students so we can calculate counts with Count() (BR5).
        List<Hostel> hostels = _context.Hostels
            .Include(h => h.Rooms)
            .ThenInclude(r => r.Beds)
            .Include(h => h.Students)
            .Where(h => h.OwnerId == ownerId)
            .OrderBy(h => h.Name)
            .ToList();

        var model = new List<HostelListViewModel>();
        foreach (Hostel hostel in hostels)
        {
            model.Add(new HostelListViewModel
            {
                Id = hostel.Id,
                Name = hostel.Name,
                Address = hostel.Address,
                WardenName = hostel.WardenName,
                RoomCount = hostel.Rooms.Count(),
                BedCount = hostel.Rooms.Sum(r => r.Beds.Count()),
                ActiveStudentCount = hostel.Students.Count(s => s.IsActive)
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
    public IActionResult Create(HostelViewModel model, List<IFormFile>? images)
    {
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

        var hostel = new Hostel
        {
            OwnerId = ownerId, // Always set on the server, never from the form.
            Name = name,
            Address = model.Address.Trim(),
            WardenName = model.WardenName.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Amenities = string.IsNullOrWhiteSpace(model.Amenities) ? null : model.Amenities.Trim(),
            HouseRules = string.IsNullOrWhiteSpace(model.HouseRules) ? null : model.HouseRules.Trim()
        };

        string? imageError = ValidateAndSaveHostelImages(images, hostel);
        if (imageError != null)
        {
            TempData["Error"] = imageError;
            return View(model);
        }

        _context.Hostels.Add(hostel);
        _context.SaveChanges();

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
            Description = hostel.Description,
            Amenities = hostel.Amenities,
            HouseRules = hostel.HouseRules
        };

        return View(model);
    }

    // POST: /Hostel/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, HostelViewModel model, List<IFormFile>? images)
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

        string? imageError = ValidateAndSaveHostelImages(images, hostel);
        if (imageError != null)
        {
            TempData["Error"] = imageError;
            return View(model);
        }

        hostel.Name = name;
        hostel.Address = model.Address.Trim();
        hostel.WardenName = model.WardenName.Trim();
        hostel.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        hostel.Amenities = string.IsNullOrWhiteSpace(model.Amenities) ? null : model.Amenities.Trim();
        hostel.HouseRules = string.IsNullOrWhiteSpace(model.HouseRules) ? null : model.HouseRules.Trim();

        _context.SaveChanges();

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

        bool hasStudents = _context.Students.Any(s => s.HostelId == hostel.Id);
        if (hasStudents)
        {
            TempData["Error"] = "Cannot delete this hostel because it has student records.";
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
