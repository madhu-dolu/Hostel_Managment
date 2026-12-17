using System.Diagnostics;
using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HostelManager.Controllers;

// Requires the user to be logged in to see Home pages.
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class HomeController : Controller
{
    private readonly HostelDbContext _context;

    public HomeController(HostelDbContext context)
    {
        _context = context;
    }

    // Reads the logged-in user's Id from the login cookie (Rule 4.14).
    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    public IActionResult Index()
    {
        // Students land on My Dashboard; Owners land on the Owner Dashboard.
        if (User.IsInRole("Student"))
        {
            return RedirectToAction("MyDashboard", "Dashboard");
        }

        if (User.IsInRole("Owner"))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        string userId = GetUserId();

        // Look up the owner's DisplayName from OwnerProfiles.
        OwnerProfile? profile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == userId);

        ViewBag.DisplayName = profile != null ? profile.DisplayName : User.Identity?.Name;
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
