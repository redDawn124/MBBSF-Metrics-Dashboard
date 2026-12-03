namespace MBBSFMetricsDashboard.Models;

public sealed class DashboardSummaryViewModel
{
    public bool HasData { get; init; }
    public string Overview { get; init; } = string.Empty;
    public IReadOnlyList<string> KeyMetrics { get; init; } = [];
    public IReadOnlyList<string> Trends { get; init; } = [];
}
