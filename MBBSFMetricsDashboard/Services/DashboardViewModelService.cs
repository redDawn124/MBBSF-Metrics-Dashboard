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
        string? courseraCourse = null,
        CancellationToken cancellationToken = default)
    {
        var selectedCourseraSort = DashboardViewModelFactory.NormalizeCourseraSort(courseraSort);
        var courseraRows = await db.CourseraRecords
            .AsNoTracking()
            .OrderBy(row => row.CourseName)
            .ThenBy(row => row.StudentName)
            .ToListAsync(cancellationToken);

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
            courseraCourse,
            selectedCourseraSort,
            DashboardViewModelFactory.NormalizeActiveTabId(activeTabId));
    }

    public async Task<CourseraFilterResultViewModel?> FilterCourseraAsync(
        string course,
        string? courseraSort,
        CancellationToken cancellationToken = default)
    {
        var selectedCourseraSort = DashboardViewModelFactory.NormalizeCourseraSort(courseraSort);
        var availableCourses = await db.CourseraRecords
            .AsNoTracking()
            .Select(row => row.CourseName.Trim())
            .Distinct()
            .ToListAsync(cancellationToken);
        var selectedCourse = availableCourses.FirstOrDefault(value =>
            string.Equals(value, course.Trim(), StringComparison.OrdinalIgnoreCase));
        if (selectedCourse is null)
        {
            return null;
        }

        var rows = await db.CourseraRecords
            .AsNoTracking()
            .Where(row => EF.Functions.Collate(row.CourseName.Trim(), "NOCASE") == selectedCourse)
            .OrderBy(row => row.StudentName)
            .ToListAsync(cancellationToken);
        var source = DashboardViewModelFactory.CreateCourseraSource(rows, selectedCourse, selectedCourseraSort);
        return new CourseraFilterResultViewModel
        {
            SelectedCourse = source.SelectedCourseraCourse,
            Table = source.Table,
            Charts = source.Charts,
            Summary = source.Summary,
            Kpis = source.CourseraKpis,
            HasResults = source.Table.Rows.Count > 0
        };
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
            var mentorMatchValues = DashboardViewModelFactory.GoogleFormsMentorMatchValues(mentor);
            query = query.Where(contact =>
                mentorMatchValues.Contains(EF.Functions.Collate(contact.MentorName.Trim(), "NOCASE")));
        }

        if (communicationMethod is not null)
        {
            communicationMethod = communicationMethod.Trim();
            query = query.Where(contact =>
                EF.Functions.Collate(contact.CommunicationMethod.Trim(), "NOCASE") == communicationMethod);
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
            Summary = source.Summary,
            HasResults = rows.Count > 0
        };
    }

    public async Task<IReadOnlyList<string>> GetCognitoSchoolsAsync(
        string county,
        CancellationToken cancellationToken = default)
    {
        county = county.Trim();
        return await db.CognitoApplicants
            .AsNoTracking()
            .Where(applicant => EF.Functions.Collate(applicant.County, "NOCASE") == county)
            .Select(applicant => applicant.SchoolLocation)
            .Distinct()
            .OrderBy(school => school)
            .ToListAsync(cancellationToken);
    }

    public async Task<CognitoFilterResultViewModel> FilterCognitoAsync(
        string? county,
        string? school,
        string? major,
        CancellationToken cancellationToken = default)
    {
        county = string.IsNullOrWhiteSpace(county) ? null : county.Trim();
        school = string.IsNullOrWhiteSpace(school) || county is null ? null : school.Trim();
        major = string.IsNullOrWhiteSpace(major) ? null : major.Trim();

        var query = db.CognitoApplicants.AsNoTracking();
        if (county is not null)
        {
            query = query.Where(applicant =>
                EF.Functions.Collate(applicant.County, "NOCASE") == county);
        }

        if (school is not null)
        {
            query = query.Where(applicant =>
                EF.Functions.Collate(applicant.SchoolLocation, "NOCASE") == school);
        }

        if (major is not null)
        {
            query = query.Where(applicant =>
                EF.Functions.Collate(applicant.MajorOfChoice, "NOCASE") == major);
        }

        var rows = await query
            .OrderBy(applicant => applicant.ApplicantName)
            .ToListAsync(cancellationToken);
        var source = DashboardViewModelFactory.CreateCognitoSource(rows, county is not null, school is not null);

        return new CognitoFilterResultViewModel
        {
            Table = source.Table,
            Charts = source.Charts,
            Summary = source.Summary,
            HasResults = rows.Count > 0
        };
    }
}
