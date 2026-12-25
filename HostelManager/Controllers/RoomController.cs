using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Manages rooms inside the logged-in owner's hostels (BR20, BR21, BR22, BR27-BR31).
[Authorize(Roles = "Owner")]
public class RoomController : Controller
{
    private readonly HostelDbContext _context;
    private readonly IWebHostEnvironment _env;

    public RoomController(HostelDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // Gets the logged-in owner's Identity UserId from the login cookie (Rule 4.14).
    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // Validates and saves one room photo (.jpg, .jpeg, .png, max 5 MB) to wwwroot/uploads/rooms.
    private string? SaveRoomPhoto(IFormFile? photo, out string? errorMessage)
    {
        errorMessage = null;
        if (photo == null || photo.Length == 0)
        {
            return null;
        }

        string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };

        if (!allowedExtensions.Contains(extension))
        {
            errorMessage = "Only .jpg, .jpeg, and .png photos are allowed.";
            return null;
        }

        // Maximum file size: 5 MB (5 * 1024 * 1024 bytes).
        if (photo.Length > 5 * 1024 * 1024)
        {
            errorMessage = "Each room photo must be 5 MB or smaller.";
            return null;
        }

        string folder = Path.Combine(_env.WebRootPath, "uploads", "rooms");
        Directory.CreateDirectory(folder);

        // Use a GUID file name so names never clash or expose unsafe characters.
        string newFileName = Guid.NewGuid().ToString() + extension;
        string fullPath = Path.Combine(folder, newFileName);

        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            photo.CopyTo(stream);
        }

        return newFileName;
    }

    // Deletes a room photo from wwwroot/uploads/rooms if it exists on disk.
    private void DeleteRoomPhoto(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        string fullPath = Path.Combine(_env.WebRootPath, "uploads", "rooms", fileName);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    // GET: /Room?hostelId=1
    [HttpGet]
    public IActionResult Index(int hostelId)
    {
        string ownerId = GetOwnerId();

        // Check that this hostel exists and belongs to the logged-in owner (BR21).
        Hostel? hostel = _context.Hostels
            .FirstOrDefault(h => h.Id == hostelId && h.OwnerId == ownerId);

        if (hostel == null)
        {
            return NotFound();
        }

        // Load all rooms of this hostel with their Beds and active HostelMemberships, then calculate counts using Count().
        List<Room> rooms = _context.Rooms
            .Include(r => r.Beds)
            .Where(r => r.HostelId == hostel.Id)
            .OrderBy(r => r.RoomNumber)
            .ToList();

        var filledBedIds = _context.HostelMemberships
            .Where(m => m.HostelId == hostel.Id && m.Status == MembershipStatus.Active && m.BedId != null)
            .Select(m => m.BedId!.Value)
            .ToHashSet();

        var model = new List<RoomListViewModel>();
        foreach (Room room in rooms)
        {
            int totalBeds = room.Beds.Count();
            int filledBeds = room.Beds.Count(b => filledBedIds.Contains(b.Id));
            int availableBeds = totalBeds - filledBeds;

            model.Add(new RoomListViewModel
            {
                Id = room.Id,
                RoomNumber = room.RoomNumber,
                ImageFileName = room.ImageFileName,
                PricePerBed = room.PricePerBed,
                TotalBeds = totalBeds,
                FilledBeds = filledBeds,
                AvailableBeds = availableBeds
            });
        }

        ViewBag.Hostel = hostel;
        return View(model);
    }

    // GET: /Room/Details/5 (BR31)
    [HttpGet]
    public IActionResult Details(int id)
    {
        string ownerId = GetOwnerId();

        // Load room + hostel + beds + extra images, checking ownership (BR20, BR21).
        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .Include(r => r.Beds)
            .Include(r => r.RoomImages)
            .FirstOrDefault(r => r.Id == id && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        var activeMemberships = _context.HostelMemberships
            .Where(m => m.RoomId == room.Id && m.Status == MembershipStatus.Active && m.BedId != null)
            .ToList();

        var userIds = activeMemberships.Select(m => m.UserId).Distinct().ToList();
        var namesByUserId = _context.ResidentProfiles
            .Where(rp => userIds.Contains(rp.UserId))
            .ToDictionary(rp => rp.UserId, rp => rp.FullName);

        var occupancyByBedId = activeMemberships
            .GroupBy(m => m.BedId!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        int totalBeds = room.Beds.Count();
        int filledBeds = room.Beds.Count(b => occupancyByBedId.ContainsKey(b.Id));
        int emptyBeds = totalBeds - filledBeds;

        var bedItems = new List<BedListItemViewModel>();
        foreach (Bed bed in room.Beds.OrderBy(b => b.BedNumber))
        {
            bool isFilled = occupancyByBedId.TryGetValue(bed.Id, out HostelMembership? occupant);
            string? residentName = null;
            if (isFilled && occupant != null)
            {
                residentName = namesByUserId.TryGetValue(occupant.UserId, out var fullName)
                    ? fullName
                    : "Resident";
            }

            bedItems.Add(new BedListItemViewModel
            {
                Id = bed.Id,
                BedNumber = bed.BedNumber,
                IsFilled = isFilled,
                ResidentName = residentName
            });
        }

        // Collect all extra image file names so the Details view can display every photo.
        var extraImages = new List<string>();
        foreach (RoomImage img in room.RoomImages)
        {
            extraImages.Add(img.FileName);
        }

        var model = new RoomDetailsViewModel
        {
            Id = room.Id,
            HostelId = room.HostelId,
            HostelName = room.Hostel!.Name,
            RoomNumber = room.RoomNumber,
            ImageFileName = room.ImageFileName,
            ExtraImages = extraImages,
            PricePerBed = room.PricePerBed,
            HasAttachedBathroom = room.HasAttachedBathroom,
            TotalBeds = totalBeds,
            FilledBeds = filledBeds,
            EmptyBeds = emptyBeds,
            Beds = bedItems
        };

        return View(model);
    }

    // GET: /Room/Create?hostelId=1
    [HttpGet]
    public IActionResult Create(int hostelId)
    {
        string ownerId = GetOwnerId();

        Hostel? hostel = _context.Hostels
            .FirstOrDefault(h => h.Id == hostelId && h.OwnerId == ownerId);

        if (hostel == null)
        {
            return NotFound();
        }

        var model = new RoomCreateViewModel
        {
            HostelId = hostel.Id,
            HostelName = hostel.Name,
            NumberOfBeds = 1
        };

        return View(model);
    }

    // POST: /Room/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(RoomCreateViewModel model)
    {
        string ownerId = GetOwnerId();

        // Re-check that the chosen HostelId belongs to the logged-in owner (BR22).
        Hostel? hostel = _context.Hostels
            .FirstOrDefault(h => h.Id == model.HostelId && h.OwnerId == ownerId);

        if (hostel == null)
        {
            return NotFound();
        }

        model.HostelName = hostel.Name;

        // First (main) room image is mandatory.
        if (model.MainPhoto == null || model.MainPhoto.Length == 0)
        {
            ModelState.AddModelError(nameof(model.MainPhoto), "Please upload the main room photo.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string roomNumber = model.RoomNumber.Trim();

        // Room numbers must be unique inside one hostel.
        bool duplicateExists = _context.Rooms
            .Any(r => r.HostelId == hostel.Id && r.RoomNumber == roomNumber);

        if (duplicateExists)
        {
            ModelState.AddModelError(nameof(model.RoomNumber), "This hostel already has a room with that number.");
            return View(model);
        }

        // Save the mandatory main image first.
        string? mainImageFileName = SaveRoomPhoto(model.MainPhoto, out string? mainPhotoError);
        if (mainPhotoError != null || string.IsNullOrEmpty(mainImageFileName))
        {
            ModelState.AddModelError(nameof(model.MainPhoto), mainPhotoError ?? "Please upload the main room photo.");
            return View(model);
        }

        // Validate and save any optional extra images; clean up saved files if any file fails validation.
        var savedExtraFileNames = new List<string>();
        if (model.ExtraPhotos != null)
        {
            foreach (IFormFile extraFile in model.ExtraPhotos)
            {
                if (extraFile.Length == 0)
                {
                    continue;
                }

                string? extraFileName = SaveRoomPhoto(extraFile, out string? extraError);
                if (extraError != null || string.IsNullOrEmpty(extraFileName))
                {
                    // Clean up files already written during this failed request.
                    DeleteRoomPhoto(mainImageFileName);
                    foreach (string savedName in savedExtraFileNames)
                    {
                        DeleteRoomPhoto(savedName);
                    }

                    ModelState.AddModelError(nameof(model.ExtraPhotos), extraError ?? "One of the extra photos is invalid.");
                    return View(model);
                }

                savedExtraFileNames.Add(extraFileName);
            }
        }

        var room = new Room
        {
            HostelId = hostel.Id,
            RoomNumber = roomNumber,
            ImageFileName = mainImageFileName,
            PricePerBed = model.PricePerBed,
            HasAttachedBathroom = model.HasAttachedBathroom,
            IsAirConditioned = model.IsAirConditioned
        };

        // Link each saved extra image to the RoomImages table.
        foreach (string extraName in savedExtraFileNames)
        {
            room.RoomImages.Add(new RoomImage
            {
                FileName = extraName
            });
        }

        // Automatically create Bed 1 to Bed N inside the new room.
        for (int i = 1; i <= model.NumberOfBeds; i++)
        {
            room.Beds.Add(new Bed
            {
                BedNumber = i
            });
        }

        _context.Rooms.Add(room);
        _context.SaveChanges();

        TempData["Success"] = $"Room \"{room.RoomNumber}\" with {model.NumberOfBeds} bed(s) was created.";
        return RedirectToAction("Details", new { id = room.Id });
    }

    // GET: /Room/Edit/5
    [HttpGet]
    public IActionResult Edit(int id)
    {
        string ownerId = GetOwnerId();

        // Load room together with its hostel and check ownership (BR21).
        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .FirstOrDefault(r => r.Id == id && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        var model = new RoomEditViewModel
        {
            Id = room.Id,
            HostelId = room.HostelId,
            HostelName = room.Hostel!.Name,
            RoomNumber = room.RoomNumber,
            PricePerBed = room.PricePerBed,
            HasAttachedBathroom = room.HasAttachedBathroom,
            IsAirConditioned = room.IsAirConditioned,
            ExistingImageFileName = room.ImageFileName
        };

        return View(model);
    }

    // POST: /Room/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, RoomEditViewModel model)
    {
        string ownerId = GetOwnerId();

        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .FirstOrDefault(r => r.Id == id && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        model.HostelId = room.HostelId;
        model.HostelName = room.Hostel!.Name;
        model.ExistingImageFileName = room.ImageFileName;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string roomNumber = model.RoomNumber.Trim();

        bool duplicateExists = _context.Rooms
            .Any(r => r.HostelId == room.HostelId && r.Id != id && r.RoomNumber == roomNumber);

        if (duplicateExists)
        {
            ModelState.AddModelError(nameof(model.RoomNumber), "This hostel already has a room with that number.");
            return View(model);
        }

        // If the owner uploaded a new main photo, validate and replace the old file.
        if (model.Photo != null && model.Photo.Length > 0)
        {
            string? newFileName = SaveRoomPhoto(model.Photo, out string? photoError);
            if (photoError != null)
            {
                ModelState.AddModelError(nameof(model.Photo), photoError);
                return View(model);
            }

            DeleteRoomPhoto(room.ImageFileName);
            room.ImageFileName = newFileName;
        }

        room.RoomNumber = roomNumber;
        room.PricePerBed = model.PricePerBed;
        room.HasAttachedBathroom = model.HasAttachedBathroom;
        room.IsAirConditioned = model.IsAirConditioned;
        _context.SaveChanges();

        TempData["Success"] = $"Room \"{room.RoomNumber}\" was updated.";
        return RedirectToAction("Index", new { hostelId = room.HostelId });
    }

    // GET: /Room/Delete/5
    [HttpGet]
    public IActionResult Delete(int id)
    {
        string ownerId = GetOwnerId();

        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .Include(r => r.Beds)
            .FirstOrDefault(r => r.Id == id && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        return View(room);
    }

    // POST: /Room/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        string ownerId = GetOwnerId();

        // Include RoomImages so we can delete extra image rows and files when deleting the room.
        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .Include(r => r.RoomImages)
            .FirstOrDefault(r => r.Id == id && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        // BR6: A room that has beds cannot be deleted.
        bool hasBeds = _context.Beds.Any(b => b.RoomId == room.Id);
        if (hasBeds)
        {
            TempData["Error"] = "Cannot delete this room because it still has beds. Delete its beds first.";
            return RedirectToAction("Index", new { hostelId = room.HostelId });
        }

        string? mainImage = room.ImageFileName;
        var extraImageFiles = new List<string>();
        foreach (RoomImage img in room.RoomImages)
        {
            extraImageFiles.Add(img.FileName);
        }

        int hostelId = room.HostelId;
        string roomNumber = room.RoomNumber;

        // Remove child RoomImages rows first (Restrict delete), then remove the Room row.
        if (room.RoomImages.Count > 0)
        {
            _context.RoomImages.RemoveRange(room.RoomImages);
        }

        _context.Rooms.Remove(room);
        _context.SaveChanges();

        // Delete the main photo and all extra photos from disk after the database delete succeeds.
        DeleteRoomPhoto(mainImage);
        foreach (string extraFile in extraImageFiles)
        {
            DeleteRoomPhoto(extraFile);
        }

        TempData["Success"] = $"Room \"{roomNumber}\" was deleted.";
        return RedirectToAction("Index", new { hostelId });
    }
}
