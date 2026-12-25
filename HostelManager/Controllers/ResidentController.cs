using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Resident-facing dashboard and permanent profile (works for both new Resident accounts and legacy Student accounts).
[Authorize(Roles = "Resident,Student")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ResidentController : Controller
{
    private readonly HostelDbContext _context;

    public ResidentController(HostelDbContext context)
    {
        _context = context;
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // GET: /Resident/Dashboard
    [HttpGet]
    public IActionResult Dashboard()
    {
        string userId = GetUserId();

        ResidentProfile? profile = _context.ResidentProfiles
            .FirstOrDefault(rp => rp.UserId == userId);

        HostelMembership? activeMembership = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Include(m => m.Bed)
            .FirstOrDefault(m => m.UserId == userId && m.Status == MembershipStatus.Active);

        Student? legacyStudent = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .FirstOrDefault(s => s.UserId == userId);

        OwnerProfile? hostelOwner = null;
        int? activeHostelId = activeMembership?.HostelId ?? (legacyStudent?.IsActive == true ? legacyStudent.HostelId : null);
        if (activeHostelId.HasValue)
        {
            string? ownerId = activeMembership?.Hostel?.OwnerId ?? legacyStudent?.Hostel?.OwnerId;
            if (!string.IsNullOrEmpty(ownerId))
            {
                hostelOwner = _context.OwnerProfiles.FirstOrDefault(o => o.UserId == ownerId);
            }
        }

        List<HostelMembership> pastMemberships = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Where(m => m.UserId == userId && m.Status != MembershipStatus.Active)
            .OrderByDescending(m => m.JoiningDate)
            .ToList();

        int pendingInvites = _context.ResidentInvitations
            .Count(i => (i.TargetUserId == userId || i.ClaimedByUserId == userId)
                        && (i.Status == InvitationStatus.Pending || i.Status == InvitationStatus.AwaitingOwnerConfirmation)
                        && i.ExpiresAt > DateTime.UtcNow);

        DateTime? nextDueDate = null;
        string dueStatusText = string.Empty;
        string dueBadgeClass = "status-badge--neutral";

        if (activeMembership != null)
        {
            nextDueDate = BillingRules.GetEffectiveDueDate(activeMembership.JoiningDate, activeMembership.NextDueDate ?? legacyStudent?.NextDueDate);
            var dueStatus = BillingRules.GetDueStatus(nextDueDate.Value, isActiveStay: true);
            dueStatusText = dueStatus.StatusText;
            dueBadgeClass = dueStatus.BadgeClass;
        }
        else if (legacyStudent != null && legacyStudent.IsActive)
        {
            nextDueDate = BillingRules.GetEffectiveDueDate(legacyStudent.JoinDate, legacyStudent.NextDueDate);
            var dueStatus = BillingRules.GetDueStatus(nextDueDate.Value, isActiveStay: true);
            dueStatusText = dueStatus.StatusText;
            dueBadgeClass = dueStatus.BadgeClass;
        }

        var model = new ResidentDashboardViewModel
        {
            Profile = profile,
            ActiveMembership = activeMembership,
            LegacyStudent = legacyStudent,
            HostelOwner = hostelOwner,
            PastMemberships = pastMemberships,
            PendingInvitationCount = pendingInvites,
            NextDueDate = nextDueDate,
            DueStatusText = dueStatusText,
            DueBadgeClass = dueBadgeClass
        };

        return View(model);
    }

    // GET: /Resident/Profile
    [HttpGet]
    public IActionResult Profile()
    {
        string userId = GetUserId();
        ResidentProfile? profile = _context.ResidentProfiles.FirstOrDefault(rp => rp.UserId == userId);

        if (profile == null)
        {
            return NotFound();
        }

        var model = new ResidentProfileEditViewModel
        {
            FullName = profile.FullName,
            PhoneNumber = profile.PhoneNumber,
            Email = profile.Email,
            AccountCode = profile.AccountCode,
            IsEmailVerified = profile.IsEmailVerified,
            IsPhoneVerified = profile.IsPhoneVerified
        };

        return View(model);
    }

    // POST: /Resident/Profile
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Profile(ResidentProfileEditViewModel model)
    {
        string userId = GetUserId();
        ResidentProfile? profile = _context.ResidentProfiles.FirstOrDefault(rp => rp.UserId == userId);

        if (profile == null)
        {
            return NotFound();
        }

        model.Email = profile.Email;
        model.AccountCode = profile.AccountCode;
        model.IsEmailVerified = profile.IsEmailVerified;
        model.IsPhoneVerified = profile.IsPhoneVerified;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        profile.FullName = model.FullName.Trim();
        profile.PhoneNumber = model.PhoneNumber.Trim();
        profile.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();

        TempData["Success"] = "Your profile has been updated.";
        return RedirectToAction("Profile");
    }
}
