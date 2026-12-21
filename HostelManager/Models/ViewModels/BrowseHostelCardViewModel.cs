namespace HostelManager.Models.ViewModels;

// Safe, read-only card data for the public Home/Hostels listing (BR35, BR36).
public class BrowseHostelCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? HostelType { get; set; }
    public List<string> ImageFileNames { get; set; } = new();
    public decimal? StartingRent { get; set; }
    public string RatingText { get; set; } = "New";
}
