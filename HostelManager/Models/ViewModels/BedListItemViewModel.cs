namespace HostelManager.Models.ViewModels;

// Displays one bed row with its status: Filled (with resident name) or Available (BR29).
public class BedListItemViewModel
{
    public int Id { get; set; }
    public int BedNumber { get; set; }
    public bool IsFilled { get; set; }
    public string? ResidentName { get; set; }
}
