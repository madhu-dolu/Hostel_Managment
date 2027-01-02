using System.Diagnostics;
using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Requires login by default; Index and Hostels are explicitly [AllowAnonymous] for guests (BR34).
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

    // Builds a https://wa.me/... link using digits only (prepends 91 for 10-digit Indian numbers).
    private static string? BuildWhatsAppUrl(string? rawNumber)
    {
        if (string.IsNullOrWhiteSpace(rawNumber))
        {
            return null;
        }

        string digits = new string(rawNumber.Where(char.IsDigit).ToArray());
        if (digits.Length == 0)
        {
            return null;
        }

        if (digits.Length == 10)
        {
            digits = "91" + digits;
        }

        return "https://wa.me/" + digits;
    }

    // Shared helper that loads public hostel cards (with optional name/address search).
    private const int HostelPageSize = 12;

    private List<BrowseHostelCardViewModel> BuildHostelCards(string? search, int page, out int pageCount, out int currentPage)
    {
        // Read-only public query: load hostels with their photos and rooms (for starting rent only).
        var query = _context.Hostels
            .AsNoTracking()
            .AsSplitQuery()
            .Include(h => h.Images)
            .Include(h => h.Rooms)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(h => h.Name.Contains(term) || h.Address.Contains(term));
        }

        int totalHostels = query.Count();
        pageCount = Math.Max(1, (int)Math.Ceiling(totalHostels / (double)HostelPageSize));
        currentPage = Math.Clamp(page, 1, pageCount);

        List<Hostel> hostels = query
            .OrderBy(h => h.Name)
            .ThenBy(h => h.Id)
            .Skip((currentPage - 1) * HostelPageSize)
            .Take(HostelPageSize)
            .ToList();

        // Only calculate ratings for hostels displayed on this page.
        List<int> hostelIds = hostels.Select(h => h.Id).ToList();
        var ratingStats = _context.Feedbacks
            .Where(f => !f.IsHiddenByOwner && hostelIds.Contains(f.HostelId))
            .GroupBy(f => f.HostelId)
            .Select(g => new
            {
                HostelId = g.Key,
                Count = g.Count(),
                Average = g.Average(f => f.Rating)
            })
            .ToDictionary(x => x.HostelId);

        var cards = new List<BrowseHostelCardViewModel>();
        foreach (Hostel hostel in hostels)
        {
            // Cover image comes from the lowest DisplayOrder, then lowest Id.
            List<string> orderedImages = hostel.Images
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Id)
                .Select(i => i.ImagePath)
                .ToList();

            // Lowest PricePerBed among rooms with PricePerBed > 0 (null if none).
            List<decimal> pricedRooms = hostel.Rooms
                .Where(r => r.PricePerBed > 0)
                .Select(r => r.PricePerBed)
                .ToList();

            decimal? startingRent = pricedRooms.Count > 0 ? pricedRooms.Min() : null;

            string ratingText = ratingStats.TryGetValue(hostel.Id, out var stats) && stats.Count > 0
                ? $"{stats.Average:0.0} ({stats.Count})"
                : "New";

            cards.Add(new BrowseHostelCardViewModel
            {
                Id = hostel.Id,
                Name = hostel.Name,
                Address = hostel.Address,
                HostelType = hostel.HostelType,
                ImageFileNames = orderedImages,
                StartingRent = startingRent,
                RatingText = ratingText
            });
        }

        return cards;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index(string? search)
    {
        // Residents land on Resident Dashboard; Owners land on Owner Dashboard.
        if (User.IsInRole("Resident"))
        {
            return RedirectToAction("Dashboard", "Resident");
        }

        if (User.IsInRole("Owner"))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        // Guests (not logged in) see the long-scrolling editorial landing page with live hostel search.
        List<BrowseHostelCardViewModel> cards = BuildHostelCards(search, 1, out _, out _);
        ViewBag.Search = search;
        return View(cards);
    }

    // GET: /Home/Hostels (public browse listing, BR34-BR38)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Hostels(string? search, int page = 1)
    {
        List<BrowseHostelCardViewModel> cards = BuildHostelCards(search, page, out int pageCount, out int currentPage);
        ViewBag.Search = search;
        ViewBag.PageCount = pageCount;
        ViewBag.CurrentPage = currentPage;
        return View(cards);
    }

    // GET: /Home/Details/5 (publicly viewable; Contact redirects guests to Login)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Details(int id)
    {
        // Load hostel with photos and rooms->beds.
        Hostel? hostel = _context.Hostels
            .Include(h => h.Images)
            .Include(h => h.Rooms)
            .ThenInclude(r => r.Beds)
            .FirstOrDefault(h => h.Id == id);

        if (hostel == null)
        {
            return NotFound();
        }

        OwnerProfile? ownerProfile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == hostel.OwnerId);

        List<string> orderedImages = hostel.Images
            .OrderBy(i => i.DisplayOrder)
            .ThenBy(i => i.Id)
            .Select(i => i.ImagePath)
            .ToList();

        var roomRows = new List<BrowseRoomOptionViewModel>();
        foreach (Room room in hostel.Rooms.OrderByDescending(r => r.PricePerBed).ThenBy(r => r.Beds.Count).ThenBy(r => r.Id))
        {
            int bedCount = room.Beds.Count;
            string sharingText = bedCount switch
            {
                1 => "Single sharing",
                2 => "Double sharing",
                3 => "Triple sharing",
                4 => "Four sharing",
                _ => $"{bedCount} sharing"
            };

            roomRows.Add(new BrowseRoomOptionViewModel
            {
                SharingText = sharingText,
                PricePerBed = room.PricePerBed,
                BathroomType = room.HasAttachedBathroom ? "Attached" : "Shared",
                AcType = room.IsAirConditioned ? "AC" : "Non-AC"
            });
        }

        decimal? startingPrice = hostel.Rooms
            .Where(r => r.PricePerBed > 0)
            .Select(r => (decimal?)r.PricePerBed)
            .Min();

        // Split comma-separated amenities into clean badge strings.
        var amenityList = new List<string>();
        if (!string.IsNullOrWhiteSpace(hostel.Amenities))
        {
            foreach (string item in hostel.Amenities.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = item.Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    amenityList.Add(trimmed);
                }
            }
        }

        // WHY: Load only visible (not hidden by owner) feedback for this hostel, newest first.
        List<Feedback> visibleFeedback = _context.Feedbacks
            .Where(f => f.HostelId == hostel.Id && !f.IsHiddenByOwner)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .ToList();

        int feedbackCount = visibleFeedback.Count;
        double? avgRating = feedbackCount > 0 ? Math.Round(visibleFeedback.Average(f => f.Rating), 1) : null;
        string ratingText = (feedbackCount > 0 && avgRating.HasValue)
            ? $"{avgRating.Value:0.0} ({feedbackCount})"
            : "New";

        int[] distribution = new int[5];
        foreach (Feedback f in visibleFeedback)
        {
            if (f.Rating >= 1 && f.Rating <= 5)
            {
                distribution[5 - f.Rating]++;
            }
        }

        var feedbackUserIds = visibleFeedback
            .Select(f => f.UserId)
            .Where(u => !string.IsNullOrEmpty(u))
            .Distinct()
            .ToList();

        HashSet<string> verifiedResidentUserIds = _context.HostelMemberships
            .Where(m => m.HostelId == hostel.Id && feedbackUserIds.Contains(m.UserId))
            .Select(m => m.UserId)
            .ToHashSet();

        var publicFeedbackItems = visibleFeedback
            .Take(20)
            .Select(f => new PublicFeedbackItemViewModel
            {
                Rating = f.Rating,
                Comment = f.Comment,
                CreatedAt = f.CreatedAt,
                IsVerifiedResident = verifiedResidentUserIds.Contains(f.UserId)
            })
            .ToList();

        var model = new BrowseHostelDetailsViewModel
        {
            Id = hostel.Id,
            Name = hostel.Name,
            Address = hostel.Address,
            HostelType = hostel.HostelType,
            OwnerDisplayName = ownerProfile?.DisplayName ?? "Hostel Owner",
            WhatsAppUrl = BuildWhatsAppUrl(ownerProfile?.WhatsAppNumber),
            RatingText = ratingText,
            Description = hostel.Description,
            Amenities = amenityList,
            HouseRules = hostel.HouseRules,
            ImageFileNames = orderedImages,
            Rooms = roomRows,
            StartingPrice = startingPrice,
            AverageRating = avgRating,
            FeedbackCount = feedbackCount,
            RatingDistribution = distribution,
            ShowingLatestOnly = feedbackCount > 20,
            FeedbackItems = publicFeedbackItems
        };

        // BR35: Show vacancy box ONLY if the logged-in user is an Owner AND owns this hostel.
        if (User.IsInRole("Owner") && hostel.OwnerId == GetUserId())
        {
            int totalBeds = hostel.Rooms.Sum(r => r.Beds.Count);
            int activeResidents = _context.HostelMemberships
                .Count(m => m.HostelId == hostel.Id && m.Status == MembershipStatus.Active);
            int vacantBeds = totalBeds - activeResidents;
            if (vacantBeds < 0)
            {
                vacantBeds = 0;
            }

            model.ShowOwnerBox = true;
            model.TotalBeds = totalBeds;
            model.VacantBeds = vacantBeds;
        }

        return View(model);
    }

    // WHY: Public FAQ page so guests, residents, and owners can read answers without logging in.
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Faq()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
