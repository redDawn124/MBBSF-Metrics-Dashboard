using MBBSFMetricsDashboard.Data;
using MBBSFMetricsDashboard.Models;
using Microsoft.EntityFrameworkCore;

namespace MBBSFMetricsDashboard.Services;

public sealed class DashboardViewModelService(DashboardDbContext db)
{
    public async Task<DashboardViewModel> CreateAsync(
        bool canEdit,
        string? courseraSort = null,
        string? activeTabId = null,
        CancellationToken cancellationToken = default)
    {
        var selectedCourseraSort = DashboardViewModelFactory.NormalizeCourseraSort(courseraSort);
        var courseraQuery = db.CourseraRecords.AsNoTracking();
        courseraQuery = selectedCourseraSort switch
        {
            "course-name-ascending" => courseraQuery.OrderBy(row => row.CourseName).ThenBy(row => row.StudentName),
            "total-hours-ascending" => courseraQuery.OrderBy(row => row.HoursSpent).ThenBy(row => row.StudentName).ThenBy(row => row.CourseName),
            "total-hours-descending" => courseraQuery.OrderByDescending(row => row.HoursSpent).ThenBy(row => row.StudentName).ThenBy(row => row.CourseName),
            "completion-ascending" => courseraQuery.OrderBy(row => row.CompletionPercent).ThenBy(row => row.StudentName).ThenBy(row => row.CourseName),
            "completion-descending" => courseraQuery.OrderByDescending(row => row.CompletionPercent).ThenBy(row => row.StudentName).ThenBy(row => row.CourseName),
            _ => courseraQuery.OrderBy(row => row.StudentName).ThenBy(row => row.CourseName)
        };
        var courseraRows = await courseraQuery.ToListAsync(cancellationToken);

        var googleFormsRows = await db.GoogleFormsContacts
            .AsNoTracking()
            .OrderBy(row => row.MenteeName)
            .ThenBy(row => row.MentorName)
            .ToListAsync(cancellationToken);

        var cognitoRows = await db.CognitoApplicants
            .AsNoTracking()
            .OrderBy(row => row.ApplicantName)
            .ToListAsync(cancellationToken);

        return DashboardViewModelFactory.Create(
            canEdit,
            courseraRows,
            googleFormsRows,
            cognitoRows,
            selectedCourseraSort,
            DashboardViewModelFactory.NormalizeActiveTabId(activeTabId));
    }
}
