using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HostelManager.Controllers;

// Allows a logged-in Owner to view and edit their own DisplayName and UPI ID.
[Authorize(Roles = "Owner")]
public class OwnerProfileController : Controller
{
    private readonly HostelDbContext _context;

    public OwnerProfileController(HostelDbContext context)
    {
        _context = context;
    }

    // Gets the logged-in owner's Identity UserId from the login cookie (Rule 4.14).
    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // GET: /OwnerProfile
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetOwnerId();

        OwnerProfile? profile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == ownerId);

        if (profile == null)
        {
            return NotFound();
        }

        return View(profile);
    }

    // GET: /OwnerProfile/Edit
    [HttpGet]
    public IActionResult Edit()
    {
        string ownerId = GetOwnerId();

        OwnerProfile? profile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == ownerId);

        if (profile == null)
        {
            return NotFound();
        }

        var model = new OwnerProfileViewModel
        {
            DisplayName = profile.DisplayName,
            UpiId = profile.UpiId
        };

        return View(model);
    }

    // POST: /OwnerProfile/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(OwnerProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string ownerId = GetOwnerId();

        OwnerProfile? profile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == ownerId);

        if (profile == null)
        {
            return NotFound();
        }

        profile.DisplayName = model.DisplayName.Trim();
        profile.UpiId = model.UpiId.Trim();

        _context.SaveChanges();

        TempData["Success"] = "Your profile has been updated.";
        return RedirectToAction("Index");
    }
}
