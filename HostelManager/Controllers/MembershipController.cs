using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Owner-side management of HostelMemberships, room/bed transfers, offline KeyDeposits, and resident departures.
[Authorize(Roles = "Owner")]
public class MembershipController : Controller
{
    private readonly HostelDbContext _context;

    public MembershipController(HostelDbContext context)
    {
        _context = context;
    }

    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // GET: /Membership
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetOwnerId();

        List<HostelMembership> memberships = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Include(m => m.Bed)
            .Include(m => m.KeyDeposit)
            .Where(m => m.Hostel!.OwnerId == ownerId)
            .OrderBy(m => m.Status)
            .ThenByDescending(m => m.JoiningDate)
            .ToList();

        Dictionary<string, ResidentProfile> profiles = _context.ResidentProfiles
            .ToDictionary(rp => rp.UserId);

        ViewBag.Profiles = profiles;
        return View(memberships);
    }

    // GET: /Membership/Details/5
    [HttpGet]
    public IActionResult Details(int id)
    {
        string ownerId = GetOwnerId();

        HostelMembership? membership = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Include(m => m.Bed)
            .Include(m => m.KeyDeposit)
            .FirstOrDefault(m => m.Id == id && m.Hostel!.OwnerId == ownerId);

        if (membership == null)
        {
            return NotFound();
        }

        ViewBag.Profile = _context.ResidentProfiles.FirstOrDefault(rp => rp.UserId == membership.UserId);

        // Load free beds in THIS owner's hostels for room/bed transfer dropdown.
        HashSet<int> occupiedBedIds = _context.HostelMemberships
            .Where(m => m.Status == MembershipStatus.Active && m.BedId != null && m.Id != membership.Id)
            .Select(m => m.BedId!.Value)
            .ToHashSet();

        ViewBag.FreeBeds = _context.Beds
            .Include(b => b.Room)
            .ThenInclude(r => r!.Hostel)
            .Include(b => b.Student)
            .Where(b => b.Room!.Hostel!.OwnerId == ownerId
                        && (b.Student == null || !b.Student.IsActive || b.Id == membership.BedId)
                        && !occupiedBedIds.Contains(b.Id))
            .OrderBy(b => b.Room!.Hostel!.Name)
            .ThenBy(b => b.Room!.RoomNumber)
            .ThenBy(b => b.BedNumber)
            .Select(b => new SelectListItem
            {
                Value = b.Id.ToString(),
                Text = $"{b.Room!.Hostel!.Name} - Room {b.Room.RoomNumber} - Bed {b.BedNumber}",
                Selected = membership.BedId == b.Id
            })
            .ToList();

        return View(membership);
    }

    // POST: /Membership/TransferBed/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult TransferBed(int id, int newBedId)
    {
        string ownerId = GetOwnerId();

        using var tx = _context.Database.BeginTransaction();
        HostelMembership? membership = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.LegacyStudent)
            .FirstOrDefault(m => m.Id == id && m.Hostel!.OwnerId == ownerId);

        if (membership == null)
        {
            return NotFound();
        }

        if (membership.Status != MembershipStatus.Active)
        {
            TempData["Error"] = "Only active memberships can change room/bed.";
            return RedirectToAction("Details", new { id });
        }

        Bed? targetBed = _context.Beds
            .Include(b => b.Room)
            .ThenInclude(r => r!.Hostel)
            .Include(b => b.Student)
            .FirstOrDefault(b => b.Id == newBedId && b.Room!.Hostel!.OwnerId == ownerId);

        if (targetBed == null)
        {
            return NotFound();
        }

        bool bedOccupied = _context.HostelMemberships
            .Any(m => m.BedId == targetBed.Id && m.Status == MembershipStatus.Active && m.Id != membership.Id)
            || (targetBed.Student != null && targetBed.Student.IsActive && targetBed.Id != membership.BedId);

        if (bedOccupied)
        {
            TempData["Error"] = "Selected bed is already occupied.";
            return RedirectToAction("Details", new { id });
        }

        membership.HostelId = targetBed.Room!.HostelId;
        membership.RoomId = targetBed.RoomId;
        membership.BedId = targetBed.Id;
        membership.UpdatedAt = DateTime.UtcNow;

        if (membership.LegacyStudent != null)
        {
            membership.LegacyStudent.HostelId = targetBed.Room.HostelId;
            membership.LegacyStudent.BedId = targetBed.Id;
        }

        _context.SaveChanges();
        tx.Commit();

        TempData["Success"] = "Room and bed assignment updated.";
        return RedirectToAction("Details", new { id });
    }

    // GET: /Membership/KeyDeposit/5
    [HttpGet]
    public IActionResult KeyDeposit(int id)
    {
        string ownerId = GetOwnerId();
        HostelMembership? membership = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.KeyDeposit)
            .FirstOrDefault(m => m.Id == id && m.Hostel!.OwnerId == ownerId);

        if (membership == null)
        {
            return NotFound();
        }

        ResidentProfile? profile = _context.ResidentProfiles.FirstOrDefault(rp => rp.UserId == membership.UserId);
        KeyDepositRecord? kd = membership.KeyDeposit;

        var model = new KeyDepositUpdateViewModel
        {
            MembershipId = membership.Id,
            ResidentName = profile?.FullName ?? "Resident",
            HostelName = membership.Hostel?.Name ?? "-",
            Amount = kd?.Amount ?? 0,
            IsCollected = kd?.IsCollected ?? false,
            CollectedDate = kd?.CollectedDate ?? DateTime.Today,
            RefundStatus = kd?.RefundStatus ?? KeyDepositRefundStatus.NotCollected,
            RefundedAmount = kd?.RefundedAmount ?? 0,
            RefundDate = kd?.RefundDate,
            Remarks = kd?.Remarks
        };

        return View(model);
    }

    // POST: /Membership/KeyDeposit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult KeyDeposit(int id, KeyDepositUpdateViewModel model)
    {
        string ownerId = GetOwnerId();
        HostelMembership? membership = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.KeyDeposit)
            .FirstOrDefault(m => m.Id == id && m.Hostel!.OwnerId == ownerId);

        if (membership == null)
        {
            return NotFound();
        }

        if (model.RefundedAmount > model.Amount)
        {
            ModelState.AddModelError(nameof(model.RefundedAmount), "Refunded amount cannot exceed the collected deposit amount.");
        }

        if (!model.IsCollected && model.RefundedAmount > 0)
        {
            ModelState.AddModelError(nameof(model.RefundedAmount), "Cannot record a refund when the deposit has not been collected.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        KeyDepositRecord kd = membership.KeyDeposit ?? new KeyDepositRecord { HostelMembershipId = membership.Id };
        kd.Amount = model.Amount;
        kd.IsCollected = model.IsCollected;
        kd.CollectedDate = model.IsCollected ? (model.CollectedDate ?? DateTime.Today) : null;
        kd.RefundedAmount = model.IsCollected ? model.RefundedAmount : 0;
        kd.RefundDate = model.RefundedAmount > 0 ? (model.RefundDate ?? DateTime.Today) : null;
        kd.Remarks = string.IsNullOrWhiteSpace(model.Remarks) ? null : model.Remarks.Trim();
        kd.UpdatedAt = DateTime.UtcNow;

        if (!model.IsCollected)
        {
            kd.RefundStatus = KeyDepositRefundStatus.NotCollected;
        }
        else if (kd.RefundedAmount <= 0)
        {
            kd.RefundStatus = KeyDepositRefundStatus.Held;
        }
        else if (kd.RefundedAmount < kd.Amount)
        {
            kd.RefundStatus = KeyDepositRefundStatus.PartiallyRefunded;
        }
        else
        {
            kd.RefundStatus = KeyDepositRefundStatus.FullyRefunded;
        }

        if (membership.KeyDeposit == null)
        {
            _context.KeyDepositRecords.Add(kd);
        }

        _context.SaveChanges();

        TempData["Success"] = "Offline key deposit record updated.";
        return RedirectToAction("Details", new { id });
    }

    // POST: /Membership/Vacate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Vacate(int id, DateTime? vacatingDate)
    {
        string ownerId = GetOwnerId();

        HostelMembership? membership = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.LegacyStudent)
            .FirstOrDefault(m => m.Id == id && m.Hostel!.OwnerId == ownerId);

        if (membership == null)
        {
            return NotFound();
        }

        if (membership.Status != MembershipStatus.Active)
        {
            TempData["Error"] = "This membership is already vacated or inactive.";
            return RedirectToAction("Details", new { id });
        }

        membership.Status = MembershipStatus.Vacated;
        membership.VacatingDate = vacatingDate?.Date ?? DateTime.Today;
        membership.BedId = null;
        membership.UpdatedAt = DateTime.UtcNow;

        // Keep legacy Student row in sync if linked.
        if (membership.LegacyStudent != null)
        {
            membership.LegacyStudent.IsActive = false;
            membership.LegacyStudent.BedId = null;
        }

        _context.SaveChanges();

        TempData["Success"] = "Resident marked as vacated and the bed is now available. You can record any offline key deposit refund below.";
        return RedirectToAction("Details", new { id });
    }
}
