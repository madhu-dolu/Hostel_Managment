using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Allows a logged-in Owner to view and edit only their own profile (BR20).
[Authorize(Roles = "Owner")]
public class OwnerProfileController : Controller
{
    private readonly HostelDbContext _context;
    private readonly IWebHostEnvironment _env;

    public OwnerProfileController(HostelDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // Gets the logged-in owner's Identity UserId from the login cookie.
    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // Validates and saves an uploaded owner image (.jpg, .jpeg, .png, max 5 MB) in wwwroot/uploads/owners.
    private string? SaveOwnerImage(IFormFile? file, out string? errorMessage)
    {
        errorMessage = null;
        if (file == null || file.Length == 0)
        {
            return null;
        }

        string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };

        if (!allowedExtensions.Contains(extension))
        {
            errorMessage = "Only .jpg, .jpeg, and .png images are allowed.";
            return null;
        }

        // Maximum file size: 5 MB (5 * 1024 * 1024 bytes).
        if (file.Length > 5 * 1024 * 1024)
        {
            errorMessage = "Image must be 5 MB or smaller.";
            return null;
        }

        string folder = Path.Combine(_env.WebRootPath, "uploads", "owners");
        Directory.CreateDirectory(folder);

        // Use a GUID file name so file names never clash or leak original names.
        string newFileName = Guid.NewGuid().ToString() + extension;
        string fullPath = Path.Combine(folder, newFileName);

        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            file.CopyTo(stream);
        }

        return newFileName;
    }

    // Deletes an old owner image from wwwroot/uploads/owners when it is replaced.
    private void DeleteOwnerImage(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        string fullPath = Path.Combine(_env.WebRootPath, "uploads", "owners", fileName);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    // Loads read-only email and Managed Properties counts for this owner only.
    private void FillSummaryData(OwnerProfileViewModel model, OwnerProfile profile, string ownerId)
    {
        var user = _context.Users.FirstOrDefault(u => u.Id == ownerId);
        model.Email = user?.Email ?? string.Empty;
        model.ExistingProfilePhotoFileName = profile.ProfilePhotoFileName;
        model.ExistingUpiQrFileName = profile.UpiQrFileName;

        // Load this owner's hostels once with their rooms, beds, and active HostelMemberships.
        List<Hostel> hostels = _context.Hostels
            .Include(h => h.Rooms)
            .ThenInclude(r => r.Beds)
            .Where(h => h.OwnerId == ownerId)
            .OrderBy(h => h.Name)
            .ToList();

        var activeCountsByHostel = _context.HostelMemberships
            .Where(m => m.Hostel!.OwnerId == ownerId && m.Status == MembershipStatus.Active)
            .GroupBy(m => m.HostelId)
            .Select(g => new { HostelId = g.Key, Count = g.Count() })
            .ToDictionary(x => x.HostelId, x => x.Count);

        int totalRooms = 0;
        int totalBeds = 0;
        int filledBeds = 0;
        var propertyItems = new List<OwnerPropertyItem>();

        foreach (Hostel hostel in hostels)
        {
            int roomCount = hostel.Rooms.Count;
            int bedCount = 0;
            foreach (Room room in hostel.Rooms)
            {
                bedCount += room.Beds.Count;
            }

            int activeResidents = activeCountsByHostel.TryGetValue(hostel.Id, out int count) ? count : 0;
            int vacant = bedCount - activeResidents;
            if (vacant < 0)
            {
                vacant = 0;
            }

            totalRooms += roomCount;
            totalBeds += bedCount;
            filledBeds += activeResidents;

            propertyItems.Add(new OwnerPropertyItem
            {
                HostelId = hostel.Id,
                Name = hostel.Name,
                RoomCount = roomCount,
                BedCount = bedCount,
                VacantCount = vacant
            });
        }

        model.ListedPropertiesCount = hostels.Count;
        model.TotalRoomsCount = totalRooms;
        model.FilledBedsCount = filledBeds;
        model.VacantBedsCount = totalBeds - filledBeds;
        if (model.VacantBedsCount < 0)
        {
            model.VacantBedsCount = 0;
        }
        model.Properties = propertyItems;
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

        var model = new OwnerProfileViewModel
        {
            DisplayName = profile.DisplayName,
            PhoneNumber = profile.PhoneNumber,
            WhatsAppNumber = profile.WhatsAppNumber,
            WhatsAppSameAsPhone = profile.WhatsAppSameAsPhone,
            UpiId = profile.UpiId,
            AccountHolderName = profile.AccountHolderName
        };

        FillSummaryData(model, profile, ownerId);
        return View(model);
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
            PhoneNumber = profile.PhoneNumber,
            WhatsAppNumber = profile.WhatsAppNumber,
            WhatsAppSameAsPhone = profile.WhatsAppSameAsPhone,
            UpiId = profile.UpiId,
            AccountHolderName = profile.AccountHolderName
        };

        FillSummaryData(model, profile, ownerId);
        return View(model);
    }

    // POST: /OwnerProfile/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(OwnerProfileViewModel model)
    {
        string ownerId = GetOwnerId();

        OwnerProfile? profile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == ownerId);

        if (profile == null)
        {
            return NotFound();
        }

        // If "Same as phone number" is checked, copy PhoneNumber into WhatsAppNumber before validating.
        if (model.WhatsAppSameAsPhone)
        {
            model.WhatsAppNumber = model.PhoneNumber;
            ModelState.Remove(nameof(model.WhatsAppNumber));
        }

        // Email cannot be modified for existing accounts; always preserve the stored value.
        ModelState.Remove(nameof(model.Email));
        FillSummaryData(model, profile, ownerId);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Validate and save optional Profile Photo.
        string? newProfilePhoto = null;
        if (model.ProfilePhoto != null && model.ProfilePhoto.Length > 0)
        {
            newProfilePhoto = SaveOwnerImage(model.ProfilePhoto, out string? photoError);
            if (photoError != null)
            {
                ModelState.AddModelError(nameof(model.ProfilePhoto), photoError);
                return View(model);
            }
        }

        // Validate and save optional UPI QR Code.
        string? newQrImage = null;
        if (model.UpiQrImage != null && model.UpiQrImage.Length > 0)
        {
            newQrImage = SaveOwnerImage(model.UpiQrImage, out string? qrError);
            if (qrError != null)
            {
                // Clean up newly uploaded profile photo if QR upload failed.
                DeleteOwnerImage(newProfilePhoto);
                ModelState.AddModelError(nameof(model.UpiQrImage), qrError);
                return View(model);
            }
        }

        if (newProfilePhoto != null)
        {
            DeleteOwnerImage(profile.ProfilePhotoFileName);
            profile.ProfilePhotoFileName = newProfilePhoto;
        }

        if (newQrImage != null)
        {
            DeleteOwnerImage(profile.UpiQrFileName);
            profile.UpiQrFileName = newQrImage;
        }

        profile.DisplayName = model.DisplayName.Trim();
        profile.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        profile.WhatsAppSameAsPhone = model.WhatsAppSameAsPhone;
        profile.WhatsAppNumber = model.WhatsAppSameAsPhone
            ? profile.PhoneNumber
            : (string.IsNullOrWhiteSpace(model.WhatsAppNumber) ? null : model.WhatsAppNumber.Trim());
        profile.UpiId = model.UpiId.Trim();
        profile.AccountHolderName = string.IsNullOrWhiteSpace(model.AccountHolderName) ? null : model.AccountHolderName.Trim();

        _context.SaveChanges();

        TempData["Success"] = "Your profile has been updated.";
        return RedirectToAction("Index");
    }
}
