using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Manages students for the logged-in Owner's hostels only (BR2, BR3, BR4, BR15, BR20-BR24).
[Authorize(Roles = "Owner")]
public class StudentController : Controller
{
    private readonly HostelDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public StudentController(HostelDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Gets the logged-in owner's Identity UserId from the login cookie (Rule 4.14).
    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // Helper: loads free beds belonging to this owner's hostels as "Hostel - Room - Bed".
    // Optionally includes the student's current bedId when editing.
    private List<SelectListItem> GetFreeBedOptions(string ownerId, int? currentBedId = null)
    {
        List<Bed> beds = _context.Beds
            .Include(b => b.Room)
            .ThenInclude(r => r!.Hostel)
            .Include(b => b.Student)
            .Where(b => b.Room!.Hostel!.OwnerId == ownerId
                        && (b.Student == null || b.Id == currentBedId))
            .OrderBy(b => b.Room!.Hostel!.Name)
            .ThenBy(b => b.Room!.RoomNumber)
            .ThenBy(b => b.BedNumber)
            .ToList();

        var items = new List<SelectListItem>();
        foreach (Bed bed in beds)
        {
            items.Add(new SelectListItem
            {
                Value = bed.Id.ToString(),
                Text = $"{bed.Room!.Hostel!.Name} - Room {bed.Room.RoomNumber} - Bed {bed.BedNumber}"
            });
        }

        return items;
    }

    // GET: /Student
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetOwnerId();

        // Load only students belonging to this owner's hostels (BR20).
        List<Student> students = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .Where(s => s.Hostel!.OwnerId == ownerId)
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .ToList();

        return View(students);
    }

    // GET: /Student/Details/5
    [HttpGet]
    public IActionResult Details(int id)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        return View(student);
    }

    // GET: /Student/Create
    [HttpGet]
    public IActionResult Create()
    {
        string ownerId = GetOwnerId();
        ViewBag.FreeBeds = GetFreeBedOptions(ownerId);
        return View(new StudentCreateViewModel { JoinDate = DateTime.Today });
    }

    // POST: /Student/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentCreateViewModel model)
    {
        string ownerId = GetOwnerId();
        ViewBag.FreeBeds = GetFreeBedOptions(ownerId);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Re-check that the chosen bed belongs to this owner (BR22).
        Bed? bed = _context.Beds
            .Include(b => b.Room)
            .ThenInclude(r => r!.Hostel)
            .Include(b => b.Student)
            .FirstOrDefault(b => b.Id == model.BedId && b.Room!.Hostel!.OwnerId == ownerId);

        if (bed == null)
        {
            return NotFound();
        }

        if (bed.Student != null)
        {
            ModelState.AddModelError(nameof(model.BedId), "This bed is already occupied. Please choose a free bed.");
            return View(model);
        }

        string email = model.Email.Trim();

        // BR24: Student login email must be unique in the whole system.
        IdentityUser? existingUser = await _userManager.FindByEmailAsync(email);
        bool studentEmailExists = _context.Students.Any(s => s.Email == email);

        if (existingUser != null || studentEmailExists)
        {
            ModelState.AddModelError(nameof(model.Email), "This email is already in use. Please use another email.");
            return View(model);
        }

        // Create the student's Identity login account (BR2).
        var user = new IdentityUser
        {
            UserName = email,
            Email = email
        };

        IdentityResult createResult = await _userManager.CreateAsync(user, model.TemporaryPassword);
        if (!createResult.Succeeded)
        {
            foreach (IdentityError error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // Assign the "Student" role on the server.
        await _userManager.AddToRoleAsync(user, "Student");

        // Create the Student row linked to the chosen bed's hostel and the new UserId.
        var student = new Student
        {
            HostelId = bed.Room!.HostelId,
            BedId = bed.Id,
            UserId = user.Id,
            Name = model.Name.Trim(),
            Phone = model.Phone.Trim(),
            Email = email,
            JoinDate = model.JoinDate.Date,
            MonthlyFee = model.MonthlyFee,
            NextDueDate = BillingRules.AddPeriods(model.JoinDate, 1),
            IsActive = true
        };

        _context.Students.Add(student);
        _context.SaveChanges();

        TempData["Success"] = $"Student \"{student.Name}\" was added and their login was created.";
        return RedirectToAction("Index");
    }

    // GET: /Student/Edit/5
    [HttpGet]
    public IActionResult Edit(int id)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        if (student.IsActive)
        {
            ViewBag.FreeBeds = GetFreeBedOptions(ownerId, student.BedId);
        }

        var model = new StudentEditViewModel
        {
            Id = student.Id,
            Name = student.Name,
            Phone = student.Phone,
            MonthlyFee = student.MonthlyFee,
            NextDueDate = student.NextDueDate,
            IsActive = student.IsActive,
            BedId = student.BedId
        };

        return View(model);
    }

    // POST: /Student/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, StudentEditViewModel model)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        model.IsActive = student.IsActive;
        if (student.IsActive)
        {
            ViewBag.FreeBeds = GetFreeBedOptions(ownerId, student.BedId);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (student.IsActive)
        {
            if (model.BedId == null)
            {
                ModelState.AddModelError(nameof(model.BedId), "An active student must have a bed.");
                return View(model);
            }

            // Re-check that the chosen bed belongs to this owner (BR22).
            Bed? bed = _context.Beds
                .Include(b => b.Room)
                .ThenInclude(r => r!.Hostel)
                .Include(b => b.Student)
                .FirstOrDefault(b => b.Id == model.BedId && b.Room!.Hostel!.OwnerId == ownerId);

            if (bed == null)
            {
                return NotFound();
            }

            if (bed.Student != null && bed.Id != student.BedId)
            {
                ModelState.AddModelError(nameof(model.BedId), "This bed is already occupied.");
                return View(model);
            }

            student.BedId = bed.Id;
            student.HostelId = bed.Room!.HostelId;
        }

        student.Name = model.Name.Trim();
        student.Phone = model.Phone.Trim();
        student.MonthlyFee = model.MonthlyFee;
        student.NextDueDate = model.NextDueDate.Date;

        _context.SaveChanges();

        TempData["Success"] = $"Student \"{student.Name}\" was updated.";
        return RedirectToAction("Index");
    }

    // POST: /Student/MarkAsLeft/5 (BR4: keeps student and HostelId, frees the bed)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkAsLeft(int id)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        student.IsActive = false;
        student.BedId = null; // Frees the bed; HostelId stays so owner is still known (BR4).
        _context.SaveChanges();

        TempData["Success"] = $"\"{student.Name}\" has been marked as left and their bed is now free.";
        return RedirectToAction("Index");
    }

    // GET: /Student/ResetPassword/5
    [HttpGet]
    public IActionResult ResetPassword(int id)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        var model = new StudentResetPasswordViewModel
        {
            StudentId = student.Id,
            StudentName = student.Name,
            Email = student.Email
        };

        return View(model);
    }

    // POST: /Student/ResetPassword/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, StudentResetPasswordViewModel model)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        model.StudentId = student.Id;
        model.StudentName = student.Name;
        model.Email = student.Email;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (string.IsNullOrEmpty(student.UserId))
        {
            TempData["Error"] = "This student does not have a login account yet.";
            return RedirectToAction("Details", new { id = student.Id });
        }

        IdentityUser? user = await _userManager.FindByIdAsync(student.UserId);
        if (user == null)
        {
            TempData["Error"] = "Student login account not found.";
            return RedirectToAction("Details", new { id = student.Id });
        }

        string token = await _userManager.GeneratePasswordResetTokenAsync(user);
        IdentityResult result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        TempData["Success"] = $"Password for \"{student.Name}\" has been reset.";
        return RedirectToAction("Details", new { id = student.Id });
    }

    // GET: /Student/Delete/5
    [HttpGet]
    public IActionResult Delete(int id)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        return View(student);
    }

    // POST: /Student/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        string ownerId = GetOwnerId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.Id == id && s.Hostel!.OwnerId == ownerId);

        if (student == null)
        {
            return NotFound();
        }

        string? userId = student.UserId;
        string studentName = student.Name;

        // BR15: A student who has payments cannot be deleted. Use "Mark as left".
        bool hasPayments = _context.Payments.Any(p => p.StudentId == student.Id);
        if (hasPayments)
        {
            TempData["Error"] = "This student has payment history and cannot be deleted. Use 'Mark as left' instead.";
            return RedirectToAction("Index");
        }

        try
        {
            _context.Students.Remove(student);
            _context.SaveChanges();

            if (!string.IsNullOrEmpty(userId))
            {
                IdentityUser? user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    await _userManager.DeleteAsync(user);
                }
            }

            TempData["Success"] = $"Student \"{studentName}\" was deleted.";
        }
        catch (DbUpdateException)
        {
            // BR15: Students with payments cannot be deleted; use Mark as left instead.
            TempData["Error"] = "This student has payment history and cannot be deleted. Use 'Mark as left' instead.";
        }

        return RedirectToAction("Index");
    }
}
