namespace HostelManager.Models.ViewModels;

// Safe, read-only details data for Home/Details (BR35, BR36).
public class BrowseHostelDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? HostelType { get; set; }
    public string OwnerDisplayName { get; set; } = string.Empty;
    public string? WhatsAppUrl { get; set; }
    public string RatingText { get; set; } = "New";
    public string? Description { get; set; }
    public List<string> Amenities { get; set; } = new();
    public string? HouseRules { get; set; }
    public List<string> ImageFileNames { get; set; } = new();
    public List<BrowseRoomOptionViewModel> Rooms { get; set; } = new();
    public decimal? StartingPrice { get; set; }

    // Populated ONLY when User.IsInRole("Owner") AND hostel.OwnerId == GetOwnerId().
    public bool ShowOwnerBox { get; set; }
    public int TotalBeds { get; set; }
    public int VacantBeds { get; set; }

    // Public visible feedback summary and list (never includes resident identity/contact details).
    public double? AverageRating { get; set; }
    public int FeedbackCount { get; set; }
    public int[] RatingDistribution { get; set; } = new int[5]; // index 0 = 5 stars, index 4 = 1 star
    public bool ShowingLatestOnly { get; set; }
    public List<PublicFeedbackItemViewModel> FeedbackItems { get; set; } = new();
}

// WHY: Public feedback item holding only rating, comment, verified designation, and date (BR35/BR36 privacy).
public class PublicFeedbackItemViewModel
{
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsVerifiedResident { get; set; }
}

// One room type row shown on Home/Details (no room numbers, no bed status, no residents).
public class BrowseRoomOptionViewModel
{
    public string SharingText { get; set; } = string.Empty;
    public decimal PricePerBed { get; set; }
    public string BathroomType { get; set; } = string.Empty;
    public string AcType { get; set; } = string.Empty;
}
