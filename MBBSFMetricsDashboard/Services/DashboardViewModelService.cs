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

    public async Task<GoogleFormsFilterResultViewModel> FilterGoogleFormsAsync(
        string? mentor,
        string? communicationMethod,
        int? frequency,
        CancellationToken cancellationToken = default)
    {
        mentor = string.IsNullOrWhiteSpace(mentor) ? null : mentor.Trim();
        communicationMethod = string.IsNullOrWhiteSpace(communicationMethod) ? null : communicationMethod;

        var query = db.GoogleFormsContacts.AsNoTracking();
        if (mentor is not null)
        {
            query = query.Where(contact =>
                EF.Functions.Collate(contact.MentorName, "NOCASE") == mentor);
        }

        if (communicationMethod is not null)
        {
            var methodLabel = DashboardViewModelFactory.GoogleFormsCommunicationMethodLabel(communicationMethod);
            query = query.Where(contact =>
                EF.Functions.Collate(contact.CommunicationMethod, "NOCASE") == methodLabel);
        }

        if (frequency.HasValue)
        {
            var menteesMeetingFrequency = db.GoogleFormsContacts
                .AsNoTracking()
                .GroupBy(contact => contact.MenteeName)
                .Where(group => group.Count() >= frequency.Value)
                .Select(group => group.Key);
            query = query.Where(contact => menteesMeetingFrequency.Contains(contact.MenteeName));
        }

        var rows = await query
            .OrderBy(contact => contact.MenteeName)
            .ThenBy(contact => contact.MentorName)
            .ThenBy(contact => contact.CommunicationMethod)
            .ToListAsync(cancellationToken);

        var source = DashboardViewModelFactory.CreateGoogleFormsSource(
            rows,
            [],
            mentor,
            communicationMethod,
            frequency);

        return new GoogleFormsFilterResultViewModel
        {
            Table = source.Table,
            Charts = source.Charts,
            Kpis = source.Kpis,
            HasResults = rows.Count > 0
        };
    }
}
