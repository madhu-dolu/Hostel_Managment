namespace HostelManager.Models.ViewModels;

// Shared UI view models for the _PageHeader, _StatCard, and _EmptyState partial views.
public class PageHeaderModel
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string ButtonText { get; set; } = string.Empty;
    public string ButtonController { get; set; } = string.Empty;
    public string ButtonAction { get; set; } = string.Empty;
}

public class StatCardModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}

public class EmptyStateModel
{
    public string Icon { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ButtonText { get; set; } = string.Empty;
    public string ButtonController { get; set; } = string.Empty;
    public string ButtonAction { get; set; } = string.Empty;
}
