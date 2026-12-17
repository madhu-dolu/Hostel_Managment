using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Manages beds inside a room belonging to the logged-in owner (BR20, BR21, BR22, BR29, BR30).
[Authorize(Roles = "Owner")]
public class BedController : Controller
{
    private readonly HostelDbContext _context;

    public BedController(HostelDbContext context)
    {
        _context = context;
    }

    // Gets the logged-in owner's Identity UserId from the login cookie (Rule 4.14).
    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // GET: /Bed?roomId=5
    [HttpGet]
    public IActionResult Index(int roomId)
    {
        string ownerId = GetOwnerId();

        // Load room + hostel and verify ownership (BR21).
        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .FirstOrDefault(r => r.Id == roomId && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        List<Bed> beds = _context.Beds
            .Include(b => b.Student)
            .Where(b => b.RoomId == room.Id)
            .OrderBy(b => b.BedNumber)
            .ToList();

        // Build status items (Filled with student name, or Available) for each bed (BR29).
        var model = new List<BedListItemViewModel>();
        foreach (Bed bed in beds)
        {
            bool isFilled = bed.Student != null && bed.Student.IsActive;
            model.Add(new BedListItemViewModel
            {
                Id = bed.Id,
                BedNumber = bed.BedNumber,
                IsFilled = isFilled,
                StudentName = isFilled ? bed.Student!.Name : null
            });
        }

        ViewBag.Room = room;
        return View(model);
    }

    // POST: /Bed/Add
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Add(int roomId)
    {
        string ownerId = GetOwnerId();

        // Re-check that the chosen roomId belongs to the logged-in owner (BR22).
        Room? room = _context.Rooms
            .Include(r => r.Hostel)
            .Include(r => r.Beds)
            .FirstOrDefault(r => r.Id == roomId && r.Hostel!.OwnerId == ownerId);

        if (room == null)
        {
            return NotFound();
        }

        // Find the next bed number (1 if empty, otherwise max + 1).
        int nextNumber = 1;
        if (room.Beds.Count > 0)
        {
            nextNumber = room.Beds.Max(b => b.BedNumber) + 1;
        }

        var bed = new Bed
        {
            RoomId = room.Id,
            BedNumber = nextNumber
        };

        _context.Beds.Add(bed);
        _context.SaveChanges();

        TempData["Success"] = $"Bed {nextNumber} was added to Room {room.RoomNumber}.";
        return RedirectToAction("Index", new { roomId = room.Id });
    }

    // POST: /Bed/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        string ownerId = GetOwnerId();

        // Load bed -> room -> hostel and verify ownership (BR21).
        Bed? bed = _context.Beds
            .Include(b => b.Room)
            .ThenInclude(r => r!.Hostel)
            .FirstOrDefault(b => b.Id == id && b.Room!.Hostel!.OwnerId == ownerId);

        if (bed == null)
        {
            return NotFound();
        }

        int roomId = bed.RoomId;
        int bedNumber = bed.BedNumber;

        // BR30: A filled bed (one that has an active student) cannot be deleted.
        bool isFilled = _context.Students.Any(s => s.BedId == bed.Id && s.IsActive);
        if (isFilled)
        {
            TempData["Error"] = "Cannot delete this bed because a student is currently assigned to it.";
            return RedirectToAction("Index", new { roomId });
        }

        try
        {
            _context.Beds.Remove(bed);
            _context.SaveChanges();
            TempData["Success"] = $"Bed {bedNumber} was deleted.";
        }
        catch (DbUpdateException)
        {
            // BR30: A filled bed cannot be deleted.
            TempData["Error"] = "Cannot delete this bed because a student is currently assigned to it.";
        }

        return RedirectToAction("Index", new { roomId });
    }
}
