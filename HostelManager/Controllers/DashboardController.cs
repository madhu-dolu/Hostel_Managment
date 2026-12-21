using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Hosts the Owner Dashboard (Index) and Student Dashboard (MyDashboard).
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController : Controller
{
    private readonly HostelDbContext _context;

    public DashboardController(HostelDbContext context)
    {
        _context = context;
    }

    // Gets the logged-in user's Identity UserId from the login cookie (Rule 4.14).
    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // GET: /Dashboard or /Dashboard/Index?hostelId=1 (Owner only, BR20)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index(int? hostelId)
    {
        string ownerId = GetUserId();

        // 1. Load all hostels owned by THIS owner with rooms, beds, and students (BR18, BR20).
        List<Hostel> myHostels = _context.Hostels
            .Include(h => h.Rooms)
            .ThenInclude(r => r.Beds)
            .Include(h => h.Students)
            .Where(h => h.OwnerId == ownerId)
            .OrderBy(h => h.Name)
            .ToList();

        var hostelRows = new List<HostelSummaryRow>();
        var filterOptions = new List<SelectListItem>();

        foreach (Hostel hostel in myHostels)
        {
            int rooms = hostel.Rooms.Count();
            int beds = hostel.Rooms.Sum(r => r.Beds.Count());
            int staying = hostel.Students.Count(s => s.IsActive);
            int free = beds - staying;

            hostelRows.Add(new HostelSummaryRow
            {
                HostelId = hostel.Id,
                HostelName = hostel.Name,
                RoomCount = rooms,
                BedCount = beds,
                StudentsStaying = staying,
                FreeBeds = free
            });

            filterOptions.Add(new SelectListItem
            {
                Value = hostel.Id.ToString(),
                Text = hostel.Name,
                Selected = hostelId.HasValue && hostelId.Value == hostel.Id
            });
        }

        // 2. Count Pending payment requests for this owner's hostels only (BR20).
        int pendingCount = _context.Payments
            .Count(p => p.Status == PaymentStatus.Pending && p.Student!.Hostel!.OwnerId == ownerId);

        // 3. Load active students due within 1 day or already overdue (BR17, BR20).
        DateTime cutoffDate = DateTime.Today.AddDays(1);

        var dueQuery = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .Where(s => s.Hostel!.OwnerId == ownerId
                        && s.IsActive
                        && s.NextDueDate <= cutoffDate);

        if (hostelId.HasValue)
        {
            dueQuery = dueQuery.Where(s => s.HostelId == hostelId.Value);
        }

        List<Student> dueStudents = dueQuery
            .OrderBy(s => s.NextDueDate)
            .ThenBy(s => s.Name)
            .ToList();

        var dueRows = new List<DueStudentRow>();
        foreach (Student student in dueStudents)
        {
            int daysOverdue = (DateTime.Today - student.NextDueDate.Date).Days;

            dueRows.Add(new DueStudentRow
            {
                StudentId = student.Id,
                Name = student.Name,
                HostelName = student.Hostel?.Name ?? "-",
                RoomNumber = student.Bed?.Room?.RoomNumber ?? "-",
                BedNumber = student.Bed != null ? student.Bed.BedNumber.ToString() : "-",
                NextDueDate = student.NextDueDate,
                DaysOverdue = daysOverdue,
                Amount = student.MonthlyFee
            });
        }

        var model = new OwnerDashboardViewModel
        {
            PendingPaymentCount = pendingCount,
            SelectedHostelId = hostelId,
            HostelFilterOptions = filterOptions,
            Hostels = hostelRows,
            DueStudents = dueRows
        };

        return View(model);
    }

    // GET: /Dashboard/MyDashboard (Student only, BR7)
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult MyDashboard()
    {
        // Always look up the student from the logged-in user's Id, never from the URL (BR7).
        string userId = GetUserId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .FirstOrDefault(s => s.UserId == userId);

        if (student == null)
        {
            return NotFound();
        }

        return View(student);
    }

    // GET: /Dashboard/MyProfile (Student only, BR7)
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult MyProfile()
    {
        // Always look up the student from the logged-in user's Id, never from the URL (BR7).
        string userId = GetUserId();

        Student? student = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .FirstOrDefault(s => s.UserId == userId);

        if (student == null)
        {
            return NotFound();
        }

        OwnerProfile? owner = student.Hostel != null
            ? _context.OwnerProfiles.FirstOrDefault(o => o.UserId == student.Hostel.OwnerId)
            : null;

        ViewBag.OwnerName = owner?.DisplayName ?? "Hostel Owner";
        ViewBag.OwnerPhone = owner?.PhoneNumber;
        return View(student);
    }
}
