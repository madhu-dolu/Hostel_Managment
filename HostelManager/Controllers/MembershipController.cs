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

// Owner-side management of HostelMemberships, room/bed transfers, and resident departures.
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

    private (List<MembershipRowViewModel> Items, int TotalCount, int Page, int TotalPages) BuildFilteredRows(
        string ownerId,
        int? hostelId,
        string? status,
        string? search,
        int page,
        int pageSize = 15)
    {
        var query = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Include(m => m.Bed)
            .Include(m => m.LegacyStudent)
            .Where(m => m.Hostel!.OwnerId == ownerId);

        if (hostelId.HasValue)
        {
            query = query.Where(m => m.HostelId == hostelId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            if (Enum.TryParse<MembershipStatus>(status, true, out MembershipStatus parsedStatus))
            {
                query = query.Where(m => m.Status == parsedStatus);
            }
        }

        List<HostelMembership> memberships = query
            .OrderBy(m => m.Status)
            .ThenByDescending(m => m.JoiningDate)
            .ThenByDescending(m => m.Id)
            .ToList();

        Dictionary<string, ResidentProfile> profiles = _context.ResidentProfiles
            .ToDictionary(rp => rp.UserId);

        string term = search?.Trim() ?? string.Empty;

        var matchedRows = new List<MembershipRowViewModel>();
        foreach (HostelMembership m in memberships)
        {
            profiles.TryGetValue(m.UserId, out ResidentProfile? profile);
            string fullName = profile?.FullName ?? m.LegacyStudent?.Name ?? "Resident";
            string accountCode = profile?.AccountCode ?? $"M-{m.Id}";
            string email = profile?.Email ?? m.LegacyStudent?.Email ?? "-";
            string phone = profile?.PhoneNumber ?? m.LegacyStudent?.Phone ?? "-";
            string roomNo = m.Room?.RoomNumber ?? "-";
            string bedNo = m.Bed != null ? m.Bed.BedNumber.ToString() : "-";

            if (!string.IsNullOrEmpty(term))
            {
                bool matches = fullName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || email.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || accountCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || phone.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || roomNo.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || m.Id.ToString().Equals(term, StringComparison.OrdinalIgnoreCase);

                if (!matches)
                {
                    continue;
                }
            }

            bool isActive = m.Status == MembershipStatus.Active;
            DateTime effectiveDueDate = BillingRules.GetEffectiveDueDate(m.JoiningDate, m.NextDueDate ?? m.LegacyStudent?.NextDueDate);
            var dueStatus = BillingRules.GetDueStatus(effectiveDueDate, isActive);

            matchedRows.Add(new MembershipRowViewModel
            {
                Id = m.Id,
                FullName = fullName,
                AccountCode = accountCode,
                Email = email,
                PhoneNumber = phone,
                HostelName = m.Hostel?.Name ?? "-",
                RoomNumber = roomNo,
                BedNumber = bedNo,
                JoiningDateText = UiFormat.Date(m.JoiningDate),
                NextDueDateText = isActive ? UiFormat.Date(effectiveDueDate) : "-",
                DueStatusText = dueStatus.StatusText,
                DueBadgeClass = dueStatus.BadgeClass,
                StatusText = m.Status.ToString(),
                StatusBadgeClass = isActive ? "status-badge--success" : "status-badge--neutral",
                DetailsUrl = Url.Action("Details", "Membership", new { id = m.Id }) ?? $"/Membership/Details/{m.Id}"
            });
        }

        int totalCount = matchedRows.Count;
        int totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        int safePage = Math.Clamp(page, 1, totalPages);
        List<MembershipRowViewModel> paged = matchedRows
            .Skip((safePage - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return (paged, totalCount, safePage, totalPages);
    }

    // GET: /Membership
    [HttpGet]
    public IActionResult Index(int? hostelId, string? status, string? search, int page = 1)
    {
        string ownerId = GetOwnerId();

        if (hostelId.HasValue && !_context.Hostels.Any(h => h.Id == hostelId.Value && h.OwnerId == ownerId))
        {
            return NotFound();
        }

        ViewBag.Hostels = _context.Hostels
            .Where(h => h.OwnerId == ownerId)
            .OrderBy(h => h.Name)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = h.Name,
                Selected = hostelId.HasValue && hostelId.Value == h.Id
            })
            .ToList();

        var result = BuildFilteredRows(ownerId, hostelId, status, search, page);
        ViewBag.SelectedHostelId = hostelId;
        ViewBag.SelectedStatus = string.IsNullOrWhiteSpace(status) ? "All" : status;
        ViewBag.Search = search ?? string.Empty;
        ViewBag.Page = result.Page;
        ViewBag.TotalPages = result.TotalPages;
        ViewBag.TotalCount = result.TotalCount;

        return View(result.Items);
    }

    // GET: /Membership/Filter (Dynamic AJAX filtering for Hostel dropdown + Search + Status)
    [HttpGet]
    public IActionResult Filter(int? hostelId, string? status, string? search, int page = 1)
    {
        string ownerId = GetOwnerId();

        if (hostelId.HasValue && !_context.Hostels.Any(h => h.Id == hostelId.Value && h.OwnerId == ownerId))
        {
            return NotFound();
        }

        var result = BuildFilteredRows(ownerId, hostelId, status, search, page);
        return Json(new
        {
            items = result.Items,
            totalCount = result.TotalCount,
            page = result.Page,
            totalPages = result.TotalPages
        });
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
            .Include(m => m.LegacyStudent)
            .FirstOrDefault(m => m.Id == id && m.Hostel!.OwnerId == ownerId);

        if (membership == null)
        {
            return NotFound();
        }

        bool isActive = membership.Status == MembershipStatus.Active;
        DateTime effectiveDueDate = BillingRules.GetEffectiveDueDate(membership.JoiningDate, membership.NextDueDate ?? membership.LegacyStudent?.NextDueDate);
        var dueStatus = BillingRules.GetDueStatus(effectiveDueDate, isActive);

        ViewBag.NextDueDate = effectiveDueDate;
        ViewBag.DueStatusText = dueStatus.StatusText;
        ViewBag.DueBadgeClass = dueStatus.BadgeClass;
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

    // POST: /Membership/UpdateDueDate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateDueDate(int id, DateTime nextDueDate)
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
            TempData["Error"] = "Cannot change due date for a vacated or inactive membership.";
            return RedirectToAction("Details", new { id });
        }

        membership.NextDueDate = nextDueDate.Date;
        membership.UpdatedAt = DateTime.UtcNow;

        if (membership.LegacyStudent != null)
        {
            membership.LegacyStudent.NextDueDate = nextDueDate.Date;
        }

        _context.SaveChanges();

        TempData["Success"] = $"Next due date updated to {UiFormat.Date(nextDueDate.Date)}.";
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

        TempData["Success"] = "Resident marked as vacated and the bed is now available.";
        return RedirectToAction("Details", new { id });
    }
}
