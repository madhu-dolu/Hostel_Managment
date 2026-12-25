using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Manages secure, single-use, time-limited resident onboarding invitations (Owner & Resident).
[Authorize]
public class InvitationController : Controller
{
    private readonly HostelDbContext _context;

    public InvitationController(HostelDbContext context)
    {
        _context = context;
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    private void PopulateCascadingDropdowns(string ownerId, int hostelId = 0, int roomId = 0)
    {
        ViewBag.Hostels = _context.Hostels
            .Where(h => h.OwnerId == ownerId)
            .OrderBy(h => h.Name)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = h.Name,
                Selected = h.Id == hostelId
            })
            .ToList();

        if (hostelId > 0 && _context.Hostels.Any(h => h.Id == hostelId && h.OwnerId == ownerId))
        {
            ViewBag.Rooms = _context.Rooms
                .Where(r => r.HostelId == hostelId)
                .OrderBy(r => r.RoomNumber)
                .Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = $"Room {r.RoomNumber}",
                    Selected = r.Id == roomId
                })
                .ToList();
        }
        else
        {
            ViewBag.Rooms = new List<SelectListItem>();
        }

        if (roomId > 0 && _context.Rooms.Any(r => r.Id == roomId && r.HostelId == hostelId && r.Hostel!.OwnerId == ownerId))
        {
            HashSet<int> activeMembershipBedIds = _context.HostelMemberships
                .Where(m => m.Status == MembershipStatus.Active && m.BedId != null)
                .Select(m => m.BedId!.Value)
                .ToHashSet();

            ViewBag.Beds = _context.Beds
                .Include(b => b.Student)
                .Where(b => b.RoomId == roomId
                            && (b.Student == null || !b.Student.IsActive)
                            && !activeMembershipBedIds.Contains(b.Id))
                .OrderBy(b => b.BedNumber)
                .Select(b => new SelectListItem
                {
                    Value = b.Id.ToString(),
                    Text = $"Bed {b.BedNumber}"
                })
                .ToList();
        }
        else
        {
            ViewBag.Beds = new List<SelectListItem>();
        }
    }

    // GET: /Invitation/GetRooms?hostelId=1 (Owner-isolated cascading dropdown endpoint)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult GetRooms(int hostelId)
    {
        string ownerId = GetUserId();
        bool ownsHostel = _context.Hostels.Any(h => h.Id == hostelId && h.OwnerId == ownerId);
        if (!ownsHostel)
        {
            return NotFound();
        }

        var rooms = _context.Rooms
            .Where(r => r.HostelId == hostelId)
            .OrderBy(r => r.RoomNumber)
            .Select(r => new
            {
                id = r.Id,
                roomNumber = r.RoomNumber
            })
            .ToList();

        return Json(rooms);
    }

    // GET: /Invitation/GetBeds?hostelId=1&roomId=5 (Owner-isolated cascading dropdown endpoint)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult GetBeds(int hostelId, int roomId)
    {
        string ownerId = GetUserId();
        bool ownsRoom = _context.Rooms.Any(r => r.Id == roomId && r.HostelId == hostelId && r.Hostel!.OwnerId == ownerId);
        if (!ownsRoom)
        {
            return NotFound();
        }

        HashSet<int> activeMembershipBedIds = _context.HostelMemberships
            .Where(m => m.Status == MembershipStatus.Active && m.BedId != null)
            .Select(m => m.BedId!.Value)
            .ToHashSet();

        var beds = _context.Beds
            .Include(b => b.Student)
            .Where(b => b.RoomId == roomId
                        && (b.Student == null || !b.Student.IsActive)
                        && !activeMembershipBedIds.Contains(b.Id))
            .OrderBy(b => b.BedNumber)
            .Select(b => new
            {
                id = b.Id,
                bedNumber = b.BedNumber
            })
            .ToList();

        return Json(beds);
    }

    // ==================== OWNER ACTIONS ====================

    // GET: /Invitation
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetUserId();

        // Mark expired pending invitations automatically on read.
        DateTime now = DateTime.UtcNow;
        List<ResidentInvitation> expired = _context.ResidentInvitations
            .Where(i => i.OwnerId == ownerId
                        && (i.Status == InvitationStatus.Pending || i.Status == InvitationStatus.AwaitingOwnerConfirmation)
                        && i.ExpiresAt <= now)
            .ToList();

        if (expired.Count > 0)
        {
            foreach (ResidentInvitation inv in expired)
            {
                inv.Status = InvitationStatus.Expired;
            }
            _context.SaveChanges();
        }

        List<ResidentInvitation> invitations = _context.ResidentInvitations
            .Include(i => i.Hostel)
            .Include(i => i.Room)
            .Include(i => i.Bed)
            .Where(i => i.OwnerId == ownerId)
            .OrderByDescending(i => i.CreatedAt)
            .ToList();

        return View(invitations);
    }

    // GET: /Invitation/Create
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Create()
    {
        string ownerId = GetUserId();
        PopulateCascadingDropdowns(ownerId);
        return View(new InvitationCreateViewModel());
    }

    // POST: /Invitation/Create
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(InvitationCreateViewModel model)
    {
        string ownerId = GetUserId();
        PopulateCascadingDropdowns(ownerId, model.HostelId, model.RoomId);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Verify Hostel -> Room -> Bed hierarchy and ownership on the server inside a transaction.
        using var tx = _context.Database.BeginTransaction();
        try
        {
            Hostel? hostel = _context.Hostels
                .FirstOrDefault(h => h.Id == model.HostelId && h.OwnerId == ownerId);

            if (hostel == null)
            {
                return NotFound();
            }

            Room? room = _context.Rooms
                .FirstOrDefault(r => r.Id == model.RoomId && r.HostelId == hostel.Id);

            if (room == null)
            {
                ModelState.AddModelError(nameof(model.RoomId), "Selected room does not belong to the selected hostel.");
                return View(model);
            }

            Bed? bed = _context.Beds
                .Include(b => b.Student)
                .FirstOrDefault(b => b.Id == model.BedId && b.RoomId == room.Id);

            if (bed == null)
            {
                ModelState.AddModelError(nameof(model.BedId), "Selected bed does not belong to the selected room.");
                return View(model);
            }

            bool hasActiveMembership = _context.HostelMemberships
                .Any(m => m.BedId == bed.Id && m.Status == MembershipStatus.Active);

            if ((bed.Student != null && bed.Student.IsActive) || hasActiveMembership)
            {
                ModelState.AddModelError(nameof(model.BedId), "This bed is already occupied. Please select an available bed.");
                return View(model);
            }

            // If owner entered an AccountCode, safely resolve the existing registered resident without exposing private info.
            string? targetUserId = null;
            if (!string.IsNullOrWhiteSpace(model.ExistingAccountCode))
            {
                string code = model.ExistingAccountCode.Trim().ToUpperInvariant();
                ResidentProfile? existingProfile = _context.ResidentProfiles
                    .FirstOrDefault(r => r.AccountCode == code);

                if (existingProfile == null)
                {
                    ModelState.AddModelError(nameof(model.ExistingAccountCode), "No resident account found with that Account Code.");
                    return View(model);
                }

                targetUserId = existingProfile.UserId;
            }

            string rawToken = InvitationTokenHelper.GenerateRawToken();
            string tokenHash = InvitationTokenHelper.HashToken(rawToken);

            var invitation = new ResidentInvitation
            {
                OwnerId = ownerId,
                HostelId = hostel.Id,
                RoomId = room.Id,
                BedId = bed.Id,
                IntendedName = model.IntendedName.Trim(),
                IntendedEmail = string.IsNullOrWhiteSpace(model.IntendedEmail) ? null : model.IntendedEmail.Trim(),
                IntendedPhone = model.IntendedPhone.Trim(),
                TargetUserId = targetUserId,
                ProposedJoiningDate = model.ProposedJoiningDate.Date,
                MonthlyFee = model.MonthlyFee,
                OptionalKeyDepositAmount = model.OptionalKeyDepositAmount,
                KeyDepositCollected = model.KeyDepositCollected && (model.OptionalKeyDepositAmount ?? 0) > 0,
                KeyDepositNotes = string.IsNullOrWhiteSpace(model.KeyDepositNotes) ? null : model.KeyDepositNotes.Trim(),
                TokenHash = tokenHash,
                Status = InvitationStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(model.ExpiryDays)
            };

            _context.ResidentInvitations.Add(invitation);
            _context.SaveChanges();
            tx.Commit();

            string? inviteUrl = Url.Action("Claim", "Invitation", new { token = rawToken }, Request.Scheme);
            TempData["Success"] = "Invitation created! Copy the link below and share it with the resident.";
            TempData["GeneratedInviteUrl"] = inviteUrl;
            return RedirectToAction("Index");
        }
        catch
        {
            tx.Rollback();
            ModelState.AddModelError(string.Empty, "Could not create the invitation due to a conflict. Please try again.");
            return View(model);
        }
    }

    // POST: /Invitation/Regenerate/5
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Regenerate(int id)
    {
        string ownerId = GetUserId();
        ResidentInvitation? invitation = _context.ResidentInvitations
            .FirstOrDefault(i => i.Id == id && i.OwnerId == ownerId);

        if (invitation == null)
        {
            return NotFound();
        }

        if (invitation.Status == InvitationStatus.Accepted || invitation.Status == InvitationStatus.Cancelled)
        {
            TempData["Error"] = "Accepted or cancelled invitations cannot be regenerated.";
            return RedirectToAction("Index");
        }

        // Invalidate previous token by replacing TokenHash with a brand-new cryptographic token.
        string rawToken = InvitationTokenHelper.GenerateRawToken();
        invitation.TokenHash = InvitationTokenHelper.HashToken(rawToken);
        invitation.Status = InvitationStatus.Pending;
        invitation.ClaimedByUserId = null;
        invitation.ClaimedAt = null;
        invitation.ExpiresAt = DateTime.UtcNow.AddDays(7);
        _context.SaveChanges();

        string? inviteUrl = Url.Action("Claim", "Invitation", new { token = rawToken }, Request.Scheme);
        TempData["Success"] = "A new invitation link has been generated. The previous link is now invalid.";
        TempData["GeneratedInviteUrl"] = inviteUrl;
        return RedirectToAction("Index");
    }

    // POST: /Invitation/Cancel/5
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(int id)
    {
        string ownerId = GetUserId();
        ResidentInvitation? invitation = _context.ResidentInvitations
            .FirstOrDefault(i => i.Id == id && i.OwnerId == ownerId);

        if (invitation == null)
        {
            return NotFound();
        }

        if (invitation.Status == InvitationStatus.Accepted)
        {
            TempData["Error"] = "An accepted invitation cannot be cancelled.";
            return RedirectToAction("Index");
        }

        invitation.Status = InvitationStatus.Cancelled;
        _context.SaveChanges();

        TempData["Success"] = "Invitation cancelled.";
        return RedirectToAction("Index");
    }

    // POST: /Invitation/Confirm/5 (Owner confirms resident identity & activates membership inside a transaction)
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Confirm(int id)
    {
        string ownerId = GetUserId();

        using var tx = _context.Database.BeginTransaction();
        try
        {
            ResidentInvitation? invitation = _context.ResidentInvitations
                .Include(i => i.Bed)
                .ThenInclude(b => b!.Student)
                .FirstOrDefault(i => i.Id == id && i.OwnerId == ownerId);

            if (invitation == null)
            {
                return NotFound();
            }

            if (invitation.Status != InvitationStatus.AwaitingOwnerConfirmation)
            {
                TempData["Error"] = "This invitation is not awaiting owner confirmation.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrEmpty(invitation.ClaimedByUserId))
            {
                TempData["Error"] = "No resident account has claimed this invitation.";
                return RedirectToAction("Index");
            }

            // Prevent overlapping active memberships for the same resident.
            bool alreadyActiveElsewhere = _context.HostelMemberships
                .Any(m => m.UserId == invitation.ClaimedByUserId && m.Status == MembershipStatus.Active);

            if (alreadyActiveElsewhere)
            {
                TempData["Error"] = "This resident already has an active hostel membership.";
                return RedirectToAction("Index");
            }

            // Re-verify bed is still free right before activation (prevents concurrent double-assignment).
            bool bedTaken = _context.HostelMemberships
                .Any(m => m.BedId == invitation.BedId && m.Status == MembershipStatus.Active)
                || (invitation.Bed?.Student != null && invitation.Bed.Student.IsActive);

            if (bedTaken)
            {
                TempData["Error"] = "The assigned bed is no longer available.";
                return RedirectToAction("Index");
            }

            var membership = new HostelMembership
            {
                UserId = invitation.ClaimedByUserId,
                HostelId = invitation.HostelId,
                RoomId = invitation.RoomId,
                BedId = invitation.BedId,
                JoiningDate = invitation.ProposedJoiningDate,
                Status = MembershipStatus.Active,
                MonthlyFee = invitation.MonthlyFee,
                Notes = invitation.KeyDepositNotes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.HostelMemberships.Add(membership);
            _context.SaveChanges();

            if (invitation.OptionalKeyDepositAmount.HasValue && invitation.OptionalKeyDepositAmount.Value > 0)
            {
                var keyDeposit = new KeyDepositRecord
                {
                    HostelMembershipId = membership.Id,
                    Amount = invitation.OptionalKeyDepositAmount.Value,
                    IsCollected = invitation.KeyDepositCollected,
                    CollectedDate = invitation.KeyDepositCollected ? DateTime.Today : null,
                    RefundStatus = invitation.KeyDepositCollected
                        ? KeyDepositRefundStatus.Held
                        : KeyDepositRefundStatus.NotCollected,
                    RefundedAmount = 0,
                    Remarks = invitation.KeyDepositNotes,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.KeyDepositRecords.Add(keyDeposit);
            }

            invitation.Status = InvitationStatus.Accepted;
            invitation.ConfirmedAt = DateTime.UtcNow;
            _context.SaveChanges();
            tx.Commit();

            TempData["Success"] = $"Onboarding confirmed! {invitation.IntendedName} is now an active resident.";
        }
        catch
        {
            tx.Rollback();
            TempData["Error"] = "Could not confirm onboarding due to a conflict. Please verify bed availability and try again.";
        }

        return RedirectToAction("Index");
    }

    // ==================== RESIDENT ACTIONS ====================

    // GET: /Invitation/MyInvitations
    [Authorize(Roles = "Resident,Student")]
    [HttpGet]
    public IActionResult MyInvitations()
    {
        string userId = GetUserId();
        List<ResidentInvitation> invitations = _context.ResidentInvitations
            .Include(i => i.Hostel)
            .Include(i => i.Room)
            .Include(i => i.Bed)
            .Where(i => i.TargetUserId == userId || i.ClaimedByUserId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .ToList();

        return View(invitations);
    }

    // GET: /Invitation/Claim?token=...
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Claim(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return NotFound();
        }

        // Guests must log in or register first before viewing private hostel assignment details.
        if (User.Identity == null || !User.Identity.IsAuthenticated)
        {
            string returnUrl = Url.Action("Claim", "Invitation", new { token }) ?? "/";
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        if (!User.IsInRole("Resident") && !User.IsInRole("Student"))
        {
            TempData["Error"] = "Only resident accounts can claim a resident joining invitation.";
            return RedirectToAction("Index", "Home");
        }

        string tokenHash = InvitationTokenHelper.HashToken(token);
        ResidentInvitation? invitation = _context.ResidentInvitations
            .Include(i => i.Hostel)
            .Include(i => i.Room)
            .Include(i => i.Bed)
            .FirstOrDefault(i => i.TokenHash == tokenHash);

        if (invitation == null)
        {
            ViewBag.InvalidReason = "This invitation link is invalid or has been replaced.";
            return View((ResidentInvitation?)null);
        }

        string userId = GetUserId();
        if (!string.IsNullOrEmpty(invitation.TargetUserId) && invitation.TargetUserId != userId)
        {
            ViewBag.InvalidReason = "This invitation was issued for a different resident account.";
            return View((ResidentInvitation?)null);
        }

        if (invitation.ExpiresAt <= DateTime.UtcNow && invitation.Status == InvitationStatus.Pending)
        {
            invitation.Status = InvitationStatus.Expired;
            _context.SaveChanges();
        }

        ViewBag.RawToken = token;
        return View(invitation);
    }

    // POST: /Invitation/Accept/5
    [Authorize(Roles = "Resident,Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Accept(int id, string? token)
    {
        string userId = GetUserId();
        ResidentInvitation? invitation = _context.ResidentInvitations
            .FirstOrDefault(i => i.Id == id);

        if (invitation == null)
        {
            return NotFound();
        }

        // Authorize either via TargetUserId or matching valid single-use token.
        bool matchesTarget = !string.IsNullOrEmpty(invitation.TargetUserId) && invitation.TargetUserId == userId;
        bool matchesToken = !string.IsNullOrEmpty(token) && InvitationTokenHelper.HashToken(token) == invitation.TokenHash;

        if (!matchesTarget && !matchesToken)
        {
            return NotFound();
        }

        if (!string.IsNullOrEmpty(invitation.TargetUserId) && invitation.TargetUserId != userId)
        {
            return NotFound();
        }

        if (invitation.Status != InvitationStatus.Pending || invitation.ExpiresAt <= DateTime.UtcNow)
        {
            TempData["Error"] = "This invitation is no longer pending or has expired.";
            return RedirectToAction("MyInvitations");
        }

        bool hasActiveMembership = _context.HostelMemberships
            .Any(m => m.UserId == userId && m.Status == MembershipStatus.Active);

        if (hasActiveMembership)
        {
            TempData["Error"] = "You already have an active hostel membership. Please vacate your current stay before accepting a new one.";
            return RedirectToAction("MyInvitations");
        }

        invitation.ClaimedByUserId = userId;
        invitation.ClaimedAt = DateTime.UtcNow;
        invitation.Status = InvitationStatus.AwaitingOwnerConfirmation;
        _context.SaveChanges();

        TempData["Success"] = "Invitation accepted! Waiting for the hostel owner to confirm your in-person onboarding.";
        return RedirectToAction("MyInvitations");
    }

    // POST: /Invitation/Decline/5
    [Authorize(Roles = "Resident,Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Decline(int id, string? token)
    {
        string userId = GetUserId();
        ResidentInvitation? invitation = _context.ResidentInvitations
            .FirstOrDefault(i => i.Id == id);

        if (invitation == null)
        {
            return NotFound();
        }

        bool matchesTarget = !string.IsNullOrEmpty(invitation.TargetUserId) && invitation.TargetUserId == userId;
        bool matchesToken = !string.IsNullOrEmpty(token) && InvitationTokenHelper.HashToken(token) == invitation.TokenHash;

        if (!matchesTarget && !matchesToken)
        {
            return NotFound();
        }

        if (invitation.Status == InvitationStatus.Pending)
        {
            invitation.Status = InvitationStatus.Declined;
            invitation.ClaimedByUserId = userId;
            _context.SaveChanges();
        }

        TempData["Success"] = "Invitation declined.";
        return RedirectToAction("MyInvitations");
    }
}
