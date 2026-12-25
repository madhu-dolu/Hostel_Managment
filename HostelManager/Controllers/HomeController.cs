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
    private List<BrowseHostelCardViewModel> BuildHostelCards(string? search)
    {
        // Read-only public query: load hostels with their photos and rooms (for starting rent only).
        var query = _context.Hostels
            .Include(h => h.Images)
            .Include(h => h.Rooms)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(h => h.Name.Contains(term) || h.Address.Contains(term));
        }

        List<Hostel> hostels = query
            .OrderBy(h => h.Name)
            .ToList();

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

            cards.Add(new BrowseHostelCardViewModel
            {
                Id = hostel.Id,
                Name = hostel.Name,
                Address = hostel.Address,
                HostelType = hostel.HostelType,
                ImageFileNames = orderedImages,
                StartingRent = startingRent,
                RatingText = "New" // No reviews table exists yet (BR38).
            });
        }

        return cards;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index(string? search)
    {
        // Residents land on Resident Dashboard; legacy Students land on My Dashboard; Owners land on Owner Dashboard.
        if (User.IsInRole("Resident"))
        {
            return RedirectToAction("Dashboard", "Resident");
        }

        if (User.IsInRole("Student"))
        {
            return RedirectToAction("MyDashboard", "Dashboard");
        }

        if (User.IsInRole("Owner"))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        // Guests (not logged in) see the long-scrolling editorial landing page with live hostel search.
        List<BrowseHostelCardViewModel> cards = BuildHostelCards(search);
        ViewBag.Search = search;
        return View(cards);
    }

    // GET: /Home/Hostels (public browse listing, BR34-BR38)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Hostels(string? search)
    {
        List<BrowseHostelCardViewModel> cards = BuildHostelCards(search);
        ViewBag.Search = search;
        return View(cards);
    }

    // GET: /Home/Details/5 (requires login, any role, BR34-BR36)
    [Authorize]
    [HttpGet]
    public IActionResult Details(int id)
    {
        // Load hostel with photos, rooms->beds (for sharing text), and students (only for owner-only box).
        Hostel? hostel = _context.Hostels
            .Include(h => h.Images)
            .Include(h => h.Rooms)
            .ThenInclude(r => r.Beds)
            .Include(h => h.Students)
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
        foreach (Room room in hostel.Rooms.OrderBy(r => r.PricePerBed).ThenBy(r => r.Id))
        {
            int bedCount = room.Beds.Count;
            string sharingText = bedCount == 1 ? "Single Room" : $"{bedCount} Sharing";

            roomRows.Add(new BrowseRoomOptionViewModel
            {
                SharingText = sharingText,
                PricePerBed = room.PricePerBed,
                BathroomType = room.HasAttachedBathroom ? "Attached" : "Shared",
                AcType = room.IsAirConditioned ? "AC" : "Non-AC"
            });
        }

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

        var model = new BrowseHostelDetailsViewModel
        {
            Id = hostel.Id,
            Name = hostel.Name,
            Address = hostel.Address,
            HostelType = hostel.HostelType,
            OwnerDisplayName = ownerProfile?.DisplayName ?? "Hostel Owner",
            WhatsAppUrl = BuildWhatsAppUrl(ownerProfile?.WhatsAppNumber),
            RatingText = "New",
            Description = hostel.Description,
            Amenities = amenityList,
            HouseRules = hostel.HouseRules,
            ImageFileNames = orderedImages,
            Rooms = roomRows
        };

        // BR35: Show vacancy box ONLY if the logged-in user is an Owner AND owns this hostel.
        if (User.IsInRole("Owner") && hostel.OwnerId == GetUserId())
        {
            int totalBeds = hostel.Rooms.Sum(r => r.Beds.Count);
            int activeStudents = hostel.Students.Count(s => s.IsActive);
            int vacantBeds = totalBeds - activeStudents;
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
