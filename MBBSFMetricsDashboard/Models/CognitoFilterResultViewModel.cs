namespace MBBSFMetricsDashboard.Models;

public sealed class CognitoFilterResultViewModel
{
    public DashboardTableViewModel Table { get; init; } = new();
    public IReadOnlyList<DashboardChartViewModel> Charts { get; init; } = [];
    public DashboardSummaryViewModel Summary { get; init; } = new();
    public bool HasResults { get; init; }
}
