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

    public HostelController(HostelDbContext context)
    {
        _context = context;
    }

    // Gets the logged-in owner's Identity UserId from the login cookie (Rule 4.14).
    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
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
    public IActionResult Create(HostelViewModel model)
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
            WardenName = model.WardenName.Trim()
        };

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

        // Load with ownership check (BR21). Return 404 if not found or owned by someone else.
        Hostel? hostel = _context.Hostels
            .FirstOrDefault(h => h.OwnerId == ownerId && h.Id == id);

        if (hostel == null)
        {
            return NotFound();
        }

        var model = new HostelViewModel
        {
            Id = hostel.Id,
            Name = hostel.Name,
            Address = hostel.Address,
            WardenName = hostel.WardenName
        };

        return View(model);
    }

    // POST: /Hostel/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, HostelViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string ownerId = GetOwnerId();

        Hostel? hostel = _context.Hostels
            .FirstOrDefault(h => h.OwnerId == ownerId && h.Id == id);

        if (hostel == null)
        {
            return NotFound();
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

        hostel.Name = name;
        hostel.Address = model.Address.Trim();
        hostel.WardenName = model.WardenName.Trim();

        _context.SaveChanges();

        TempData["Success"] = $"Hostel \"{hostel.Name}\" was updated.";
        return RedirectToAction("Index");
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
            _context.Hostels.Remove(hostel);
            _context.SaveChanges();
            TempData["Success"] = $"Hostel \"{hostel.Name}\" was deleted.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "This hostel cannot be deleted because it has related records.";
        }

        return RedirectToAction("Index");
    }
}
