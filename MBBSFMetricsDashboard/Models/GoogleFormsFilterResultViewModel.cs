namespace MBBSFMetricsDashboard.Models;

public sealed class GoogleFormsFilterResultViewModel
{
    public DashboardTableViewModel Table { get; init; } = new();
    public IReadOnlyList<DashboardChartViewModel> Charts { get; init; } = [];
    public GoogleFormsKpiViewModel Kpis { get; init; } = new();
    public DashboardSummaryViewModel Summary { get; init; } = new();
    public bool HasResults { get; init; }
}

public sealed class GoogleFormsKpiViewModel
{
    public int TotalInteractions { get; init; }
    public int UniqueMentors { get; init; }
    public int UniqueMentees { get; init; }
}
