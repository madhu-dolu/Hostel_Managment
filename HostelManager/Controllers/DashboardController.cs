using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Hosts the Owner Dashboard (Phase 7) and Student My Dashboard (Phase 5).
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController : Controller
{
    private readonly HostelDbContext _context;

    public DashboardController(HostelDbContext context)
    {
        _context = context;
    }

    // GET: /Dashboard/MyDashboard (Student only, BR7)
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult MyDashboard()
    {
        // Always look up the student from the logged-in user's Id, never from the URL (BR7).
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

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
}
