using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Manages rooms inside the logged-in owner's hostels (BR20, BR21, BR22, BR27-BR29).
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

    // Validates and saves an optional room photo to wwwroot/uploads/rooms (Section 12.8-12.9).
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
            errorMessage = "Room photo must be 5 MB or smaller.";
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

    // Deletes an old room photo from wwwroot/uploads/rooms if it exists (Section 12.10).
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

        // Load all rooms of this hostel with their Beds and active Students, then calculate counts using Count() (BR29).
        List<Room> rooms = _context.Rooms
            .Include(r => r.Beds)
            .ThenInclude(b => b.Student)
            .Where(r => r.HostelId == hostel.Id)
            .OrderBy(r => r.RoomNumber)
            .ToList();

        var model = new List<RoomListViewModel>();
        foreach (Room room in rooms)
        {
            int totalBeds = room.Beds.Count();
            int filledBeds = room.Beds.Count(b => b.Student != null && b.Student.IsActive);
            int availableBeds = totalBeds - filledBeds;

            model.Add(new RoomListViewModel
            {
                Id = room.Id,
                RoomNumber = room.RoomNumber,
                ImageFileName = room.ImageFileName,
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

        // Load room + hostel + beds + students, checking ownership (BR20, BR21).
        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .Include(r => r.Beds)
            .ThenInclude(b => b.Student)
            .FirstOrDefault(r => r.Id == id && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        int totalBeds = room.Beds.Count();
        int filledBeds = room.Beds.Count(b => b.Student != null && b.Student.IsActive);
        int emptyBeds = totalBeds - filledBeds;

        var bedItems = new List<BedListItemViewModel>();
        foreach (Bed bed in room.Beds.OrderBy(b => b.BedNumber))
        {
            bool isFilled = bed.Student != null && bed.Student.IsActive;
            bedItems.Add(new BedListItemViewModel
            {
                Id = bed.Id,
                BedNumber = bed.BedNumber,
                IsFilled = isFilled,
                StudentName = isFilled ? bed.Student!.Name : null
            });
        }

        var model = new RoomDetailsViewModel
        {
            Id = room.Id,
            HostelId = room.HostelId,
            HostelName = room.Hostel!.Name,
            RoomNumber = room.RoomNumber,
            ImageFileName = room.ImageFileName,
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

        string? imageFileName = SaveRoomPhoto(model.Photo, out string? photoError);
        if (photoError != null)
        {
            ModelState.AddModelError(nameof(model.Photo), photoError);
            return View(model);
        }

        var room = new Room
        {
            HostelId = hostel.Id,
            RoomNumber = roomNumber,
            ImageFileName = imageFileName
        };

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

        // If the owner uploaded a new photo, validate and replace the old file (Section 12.10).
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

        Room? room = _context.Rooms
            .Include(r => r.Hostel)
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

        string? oldImage = room.ImageFileName;
        int hostelId = room.HostelId;
        string roomNumber = room.RoomNumber;

        _context.Rooms.Remove(room);
        _context.SaveChanges();

        // Remove the room's photo from disk after successful delete (Section 12.10).
        DeleteRoomPhoto(oldImage);

        TempData["Success"] = $"Room \"{roomNumber}\" was deleted.";
        return RedirectToAction("Index", new { hostelId });
    }
}
