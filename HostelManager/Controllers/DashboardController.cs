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

// Hosts the Owner Dashboard (Index).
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

    // GET: /Dashboard or /Dashboard/Index?hostelId=1&myHostelId=2 (Owner only, BR20)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index(int? hostelId, int? myHostelId)
    {
        string ownerId = GetUserId();

        // 1. Load all hostels owned by THIS owner with images, rooms, and beds (BR18, BR20).
        List<Hostel> myHostels = _context.Hostels
            .Include(h => h.Images)
            .Include(h => h.Rooms)
            .ThenInclude(r => r.Beds)
            .Where(h => h.OwnerId == ownerId)
            .OrderBy(h => h.Name)
            .ToList();

        var activeMemberships = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Include(m => m.Bed)
            .Where(m => m.Hostel!.OwnerId == ownerId && m.Status == MembershipStatus.Active)
            .ToList();

        var activeCountsByHostel = activeMemberships
            .GroupBy(m => m.HostelId)
            .ToDictionary(g => g.Key, g => g.Count());

        var activeBedIdsByHostel = activeMemberships
            .Where(m => m.BedId != null)
            .GroupBy(m => m.HostelId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.BedId!.Value).ToHashSet());

        var ownerHostelIds = myHostels.Select(h => h.Id).ToList();
        var visibleFeedbackByHostel = _context.Feedbacks
            .Where(f => ownerHostelIds.Contains(f.HostelId) && !f.IsHiddenByOwner)
            .GroupBy(f => f.HostelId)
            .ToDictionary(
                g => g.Key,
                g => new { Avg = Math.Round(g.Average(f => f.Rating), 1), Count = g.Count() });

        int? selectedPanelHostelId = (myHostelId.HasValue && ownerHostelIds.Contains(myHostelId.Value))
            ? myHostelId.Value
            : myHostels.FirstOrDefault()?.Id;

        var hostelRows = new List<HostelSummaryRow>();
        var filterOptions = new List<SelectListItem>();
        var panelFilterOptions = new List<SelectListItem>();
        var hostelOverviews = new List<HostelOverviewItem>();

        foreach (Hostel hostel in myHostels)
        {
            int rooms = hostel.Rooms.Count();
            int beds = hostel.Rooms.Sum(r => r.Beds.Count());
            int staying = activeCountsByHostel.TryGetValue(hostel.Id, out int count) ? count : 0;
            int free = Math.Max(0, beds - staying);
            int occPct = beds > 0 ? (int)Math.Round(100.0 * staying / beds) : 0;
            int availPct = beds > 0 ? Math.Max(0, 100 - occPct) : 0;

            activeBedIdsByHostel.TryGetValue(hostel.Id, out HashSet<int>? occupiedBedIds);
            occupiedBedIds ??= new HashSet<int>();

            int acTotal = hostel.Rooms.Where(r => r.IsAirConditioned).Sum(r => r.Beds.Count);
            int acOcc = hostel.Rooms.Where(r => r.IsAirConditioned).SelectMany(r => r.Beds).Count(b => occupiedBedIds.Contains(b.Id));
            int nonAcTotal = hostel.Rooms.Where(r => !r.IsAirConditioned).Sum(r => r.Beds.Count);
            int nonAcOcc = hostel.Rooms.Where(r => !r.IsAirConditioned).SelectMany(r => r.Beds).Count(b => occupiedBedIds.Contains(b.Id));

            string? coverFile = hostel.Images
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Id)
                .Select(i => i.ImagePath)
                .FirstOrDefault();

            string coverUrl = !string.IsNullOrWhiteSpace(coverFile)
                ? Url.Content($"~/uploads/hostels/{coverFile}")
                : Url.Content("~/images/hostel-default.jpg");

            double? avgRating = null;
            int reviewCount = 0;
            if (visibleFeedbackByHostel.TryGetValue(hostel.Id, out var fbStats))
            {
                avgRating = fbStats.Avg;
                reviewCount = fbStats.Count;
            }

            hostelRows.Add(new HostelSummaryRow
            {
                HostelId = hostel.Id,
                HostelName = hostel.Name,
                RoomCount = rooms,
                BedCount = beds,
                ResidentsStaying = staying,
                FreeBeds = free
            });

            hostelOverviews.Add(new HostelOverviewItem
            {
                HostelId = hostel.Id,
                Name = hostel.Name,
                Address = hostel.Address,
                CoverImageUrl = coverUrl,
                RoomCount = rooms,
                TotalBeds = beds,
                OccupiedBeds = staying,
                AvailableBeds = free,
                OccupancyPercent = occPct,
                AvailablePercent = availPct,
                AcTotalBeds = acTotal,
                AcOccupiedBeds = acOcc,
                NonAcTotalBeds = nonAcTotal,
                NonAcOccupiedBeds = nonAcOcc,
                AverageRating = avgRating,
                ReviewCount = reviewCount
            });

            filterOptions.Add(new SelectListItem
            {
                Value = hostel.Id.ToString(),
                Text = hostel.Name,
                Selected = hostelId.HasValue && hostelId.Value == hostel.Id
            });

            panelFilterOptions.Add(new SelectListItem
            {
                Value = hostel.Id.ToString(),
                Text = hostel.Name,
                Selected = selectedPanelHostelId.HasValue && selectedPanelHostelId.Value == hostel.Id
            });
        }

        // 2. Count Pending payment requests for this owner's hostels only (BR20).
        int pendingCount = _context.Payments
            .Count(p => p.Status == PaymentStatus.Pending &&
                        p.HostelMembership != null &&
                        p.HostelMembership.Hostel!.OwnerId == ownerId);

        // 3. Load active residents due within 1 day or already overdue (BR17, BR20).
        DateTime cutoffDate = DateTime.Today.AddDays(1);

        var filteredMemberships = hostelId.HasValue
            ? activeMemberships.Where(m => m.HostelId == hostelId.Value).ToList()
            : activeMemberships;

        var userIds = filteredMemberships.Select(m => m.UserId).Distinct().ToList();
        var namesByUserId = _context.ResidentProfiles
            .Where(rp => userIds.Contains(rp.UserId))
            .ToDictionary(rp => rp.UserId, rp => rp.FullName);

        var dueRows = new List<DueResidentRow>();
        foreach (HostelMembership membership in filteredMemberships)
        {
            DateTime effectiveDue = BillingRules.GetEffectiveDueDate(membership.JoiningDate, membership.NextDueDate);
            if (effectiveDue.Date > cutoffDate)
            {
                continue;
            }

            string residentName = namesByUserId.TryGetValue(membership.UserId, out var fullName)
                ? fullName
                : "Resident";

            int daysOverdue = (DateTime.Today - effectiveDue.Date).Days;

            dueRows.Add(new DueResidentRow
            {
                MembershipId = membership.Id,
                Name = residentName,
                HostelName = membership.Hostel?.Name ?? "-",
                RoomNumber = membership.Room?.RoomNumber ?? membership.Bed?.Room?.RoomNumber ?? "-",
                BedNumber = membership.Bed != null ? membership.Bed.BedNumber.ToString() : "-",
                NextDueDate = effectiveDue,
                DaysOverdue = daysOverdue,
                Amount = membership.MonthlyFee
            });
        }

        dueRows = dueRows
            .OrderBy(r => r.NextDueDate)
            .ThenBy(r => r.Name)
            .ToList();

        var model = new OwnerDashboardViewModel
        {
            PendingPaymentCount = pendingCount,
            SelectedHostelId = hostelId,
            SelectedPanelHostelId = selectedPanelHostelId,
            HostelFilterOptions = filterOptions,
            PanelHostelFilterOptions = panelFilterOptions,
            Hostels = hostelRows,
            HostelOverviews = hostelOverviews,
            DueResidents = dueRows
        };

        return View(model);
    }
}
