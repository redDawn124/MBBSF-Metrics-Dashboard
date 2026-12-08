namespace MBBSFMetricsDashboard.Models;

public sealed class CourseraFilterResultViewModel
{
    public string SelectedCourse { get; init; } = string.Empty;
    public DashboardTableViewModel Table { get; init; } = new();
    public IReadOnlyList<DashboardChartViewModel> Charts { get; init; } = [];
    public DashboardSummaryViewModel Summary { get; init; } = new();
    public CourseraKpiViewModel Kpis { get; init; } = new();
    public bool HasResults { get; init; }
}
