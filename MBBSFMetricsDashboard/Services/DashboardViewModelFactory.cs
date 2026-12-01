using System.Globalization;
using MBBSFMetricsDashboard.Data;
using MBBSFMetricsDashboard.Models;

namespace MBBSFMetricsDashboard.Services;

// Pure mapper: the rows now come from SQLite via DashboardViewModelService.
public static class DashboardViewModelFactory
{
    public const string DefaultCourseraSort = "student-name-ascending";

    private static readonly IReadOnlyList<string> CourseraSortValues =
    [
        DefaultCourseraSort,
        "course-name-ascending",
        "total-hours-ascending",
        "total-hours-descending",
        "completion-ascending",
        "completion-descending"
    ];

    private static readonly IReadOnlyList<string> DashboardTabIds = ["coursera", "google-forms", "cognito"];

    private static readonly IReadOnlyList<string> FloridaCounties =
    [
        "Alachua", "Baker", "Bay", "Bradford", "Brevard", "Broward", "Calhoun", "Charlotte", "Citrus", "Clay",
        "Collier", "Columbia", "DeSoto", "Dixie", "Duval", "Escambia", "Flagler", "Franklin", "Gadsden", "Gilchrist",
        "Glades", "Gulf", "Hamilton", "Hardee", "Hendry", "Hernando", "Highlands", "Hillsborough", "Holmes", "Indian River",
        "Jackson", "Jefferson", "Lafayette", "Lake", "Lee", "Leon", "Levy", "Liberty", "Madison", "Manatee",
        "Marion", "Martin", "Miami-Dade", "Monroe", "Nassau", "Okaloosa", "Okeechobee", "Orange", "Osceola", "Palm Beach",
        "Pasco", "Pinellas", "Polk", "Putnam", "St. Johns", "St. Lucie", "Santa Rosa", "Sarasota", "Seminole", "Sumter",
        "Suwannee", "Taylor", "Union", "Volusia", "Wakulla", "Walton", "Washington"
    ];

    private static readonly IReadOnlyList<string> SummaryTrends =
    [
        "Participation may vary over time; compare activity across reporting periods.",
        "Some groups may show higher engagement than others.",
        "Review these sample trends alongside the underlying data before drawing conclusions."
    ];

    public static bool IsCourseraSortSupported(string? courseraSort) =>
        CourseraSortValues.Contains(courseraSort ?? string.Empty, StringComparer.Ordinal);

    public static string NormalizeCourseraSort(string? courseraSort) => courseraSort switch
    {
        null => DefaultCourseraSort,
        _ when IsCourseraSortSupported(courseraSort) => courseraSort,
        _ => throw new ArgumentOutOfRangeException(nameof(courseraSort), "Unsupported Coursera sort option.")
    };

    public static string NormalizeActiveTabId(string? activeTabId) =>
        DashboardTabIds.Contains(activeTabId ?? string.Empty, StringComparer.Ordinal)
            ? activeTabId!
            : DashboardTabIds[0];

    public static bool IsFloridaCountySupported(string county) =>
        FloridaCounties.Contains(county.Trim(), StringComparer.OrdinalIgnoreCase);

    public static DashboardViewModel Create(
        bool canEdit,
        IReadOnlyList<CourseraRecord> courseraRows,
        IReadOnlyList<GoogleFormsContact> googleFormsRows,
        IReadOnlyList<CognitoApplicant> cognitoRows,
        string courseraSort,
        string activeTabId)
    {
        return new DashboardViewModel
        {
            CanEdit = canEdit,
            ActiveTabId = activeTabId,
            Sources =
            [
                CreateCourseraSource(courseraRows, courseraSort),
                CreateGoogleFormsSource(googleFormsRows, googleFormsRows, null, null, null),
                CreateCognitoSource(cognitoRows)
            ]
        };
    }

    private static MetricSourceViewModel CreateCourseraSource(IReadOnlyList<CourseraRecord> rows, string courseraSort)
    {
        var completionByStudentCourse = rows
            .GroupBy(row => (Student: row.StudentName, Course: row.CourseName))
            .Select(group => (
                Student: group.Key.Student,
                Course: group.Key.Course,
                Hours: group.Average(row => (decimal)row.HoursSpent),
                Completion: group.Average(row => (decimal)row.CompletionPercent)));

        var orderedCompletionByStudentCourse = courseraSort switch
        {
            "course-name-ascending" => completionByStudentCourse
                .OrderBy(item => item.Course).ThenBy(item => item.Student),
            "total-hours-ascending" => completionByStudentCourse
                .OrderBy(item => item.Hours).ThenBy(item => item.Student).ThenBy(item => item.Course),
            "total-hours-descending" => completionByStudentCourse
                .OrderByDescending(item => item.Hours).ThenBy(item => item.Student).ThenBy(item => item.Course),
            "completion-ascending" => completionByStudentCourse
                .OrderBy(item => item.Completion).ThenBy(item => item.Student).ThenBy(item => item.Course),
            "completion-descending" => completionByStudentCourse
                .OrderByDescending(item => item.Completion).ThenBy(item => item.Student).ThenBy(item => item.Course),
            _ => completionByStudentCourse
                .OrderBy(item => item.Student).ThenBy(item => item.Course)
        };
        var chartItems = orderedCompletionByStudentCourse.ToList();

        return new MetricSourceViewModel
        {
            Name = "Coursera",
            Id = "coursera",
            FilterKind = DashboardFilterKind.Coursera,
            SelectedCourseraSort = courseraSort,
            CourseraSortOptions =
            [
                new() { Value = DefaultCourseraSort, Text = "Student Name (A–Z)" },
                new() { Value = "course-name-ascending", Text = "Course Name (A–Z)" },
                new() { Value = "total-hours-ascending", Text = "Total Hours (Ascending)" },
                new() { Value = "total-hours-descending", Text = "Total Hours (Descending)" },
                new() { Value = "completion-ascending", Text = "Completion % (Ascending)" },
                new() { Value = "completion-descending", Text = "Completion % (Descending)" }
            ],
            SummaryText = "This sample summary highlights the overall activity in the Coursera data. The available information suggests steady participation, with changes in engagement across the reporting period.",
            SummaryTrends = SummaryTrends,
            Table = new DashboardTableViewModel
            {
                Columns = ["Student Name", "Course Name/ID", "Hours Spent", "Completion %"],
                Rows = rows.Select(row => (IReadOnlyList<string>)new[]
                {
                    row.StudentName,
                    row.CourseName,
                    row.HoursSpent.ToString("0.##", CultureInfo.InvariantCulture),
                    $"{row.CompletionPercent}%"
                }).ToList()
            },
            Charts =
            [
                new DashboardChartViewModel
                {
                    Id = "coursera-completion-chart",
                    Title = "Completion Percentage by Student and Course",
                    Type = "bar",
                    Labels = chartItems.Select(item => item.Student).ToList(),
                    SubLabels = chartItems.Select(item => item.Course).ToList(),
                    MaxValue = 100m,
                    Series =
                    [
                        new DashboardSeriesViewModel
                        {
                            Label = "Completion %",
                            Values = chartItems.Select(item => item.Completion).ToList()
                        }
                    ]
                }
            ]
        };
    }

    public static bool IsGoogleFormsCommunicationMethodSupported(string method) =>
        GoogleFormsCommunicationMethods.Any(option => string.Equals(option.Value, method, StringComparison.Ordinal));

    public static string GoogleFormsCommunicationMethodLabel(string method) =>
        GoogleFormsCommunicationMethods.First(option => string.Equals(option.Value, method, StringComparison.Ordinal)).Text;

    public static MetricSourceViewModel CreateGoogleFormsSource(
        IReadOnlyList<GoogleFormsContact> rows,
        IReadOnlyList<GoogleFormsContact> allRows,
        string? selectedMentor,
        string? selectedCommunicationMethod,
        int? selectedFrequency)
    {
        var contactsByMentee = rows
            .GroupBy(contact => contact.MenteeName)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var contactsByMentor = rows
            .GroupBy(contact => contact.MentorName)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var contactsByMethod = rows
            .GroupBy(contact => contact.CommunicationMethod)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var charts = selectedMentor is not null
            ? new[]
            {
                CreateGoogleFormsChart("google-forms-chart-1", "Communication Method Breakdown for Mentor", "pie", "Interactions", contactsByMethod),
                CreateGoogleFormsChart("google-forms-chart-2", "Contact Frequency by Mentee", "bar", "Interactions", contactsByMentee)
            }
            : selectedCommunicationMethod is not null
                ? new[]
                {
                    CreateGoogleFormsChart("google-forms-chart-1", "Interaction Count by Mentor", "bar", "Interactions", contactsByMentor),
                    CreateGoogleFormsChart("google-forms-chart-2", "Interaction Count by Mentee", "bar", "Interactions", contactsByMentee)
                }
                : selectedFrequency.HasValue
                    ? new[]
                    {
                        CreateGoogleFormsChart("google-forms-chart-1", "Contact Count by Mentor", "bar", "Interactions", contactsByMentor),
                        CreateGoogleFormsChart("google-forms-chart-2", "Communication Method Distribution", "pie", "Interactions", contactsByMethod)
                    }
                    : new[]
                    {
                        CreateGoogleFormsChart("google-forms-chart-1", "Communication Methods Used", "pie", "Interactions", contactsByMethod),
                        CreateGoogleFormsChart("google-forms-chart-2", "Contact Frequency by Mentee", "bar", "Interactions", contactsByMentee)
                    };

        return new MetricSourceViewModel
        {
            Name = "Google Forms",
            Id = "google-forms",
            FilterKind = DashboardFilterKind.GoogleForms,
            MentorOptions = allRows
                .Select(contact => contact.MentorName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            CommunicationMethodOptions = GoogleFormsCommunicationMethods,
            SummaryText = "This sample summary highlights the overall activity in the Google Forms data. The available information suggests steady participation, with changes in engagement across the reporting period.",
            SummaryTrends = SummaryTrends,
            Kpis = new GoogleFormsKpiViewModel
            {
                TotalInteractions = rows.Count,
                UniqueMentors = rows.Select(contact => contact.MentorName).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                UniqueMentees = rows.Select(contact => contact.MenteeName).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            },
            Table = new DashboardTableViewModel
            {
                Columns = ["Mentee Name", "Mentor Name", "Communication Method", "Additional Notes"],
                TruncateColumnIndex = 3,
                Rows = rows.Select(contact => (IReadOnlyList<string>)new[]
                {
                    contact.MenteeName,
                    contact.MentorName,
                    contact.CommunicationMethod,
                    contact.AdditionalNotes
                }).ToList()
            },
            Charts = charts
        };
    }

    private static DashboardChartViewModel CreateGoogleFormsChart(
        string id,
        string title,
        string type,
        string seriesLabel,
        IReadOnlyList<(string Label, decimal Count)> aggregates) => new()
    {
        Id = id,
        Title = title,
        Type = type,
        Labels = aggregates.Select(item => item.Label).ToList(),
        Series =
        [
            new DashboardSeriesViewModel
            {
                Label = seriesLabel,
                Values = aggregates.Select(item => item.Count).ToList()
            }
        ]
    };

    private static readonly IReadOnlyList<DashboardOptionViewModel> GoogleFormsCommunicationMethods =
    [
        new() { Value = "text-message", Text = "Text message" },
        new() { Value = "email", Text = "Email" },
        new() { Value = "in-person", Text = "In-person" }
    ];

    public static MetricSourceViewModel CreateCognitoSource(
        IReadOnlyList<CognitoApplicant> rows,
        bool countySelected = false,
        bool schoolSelected = false)
    {
        var applicantsByMajor = rows
            .GroupBy(applicant => applicant.MajorOfChoice)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .OrderBy(applicant => applicant.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var applicantsByCounty = rows
            .GroupBy(applicant => applicant.County)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .OrderBy(applicant => applicant.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var applicantsBySchool = rows
            .GroupBy(applicant => applicant.SchoolLocation)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .OrderBy(applicant => applicant.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var charts = new List<DashboardChartViewModel>
        {
            CreateCognitoChart("cognito-major-chart", "Applicants by Major", applicantsByMajor)
        };
        if (!countySelected || !schoolSelected)
        {
            charts.Add(countySelected
                ? CreateCognitoChart("cognito-school-chart", "Applicants by School", applicantsBySchool)
                : CreateCognitoChart("cognito-county-chart", "Applicants by County", applicantsByCounty));
        }

        return new MetricSourceViewModel
        {
            Name = "Cognito",
            Id = "cognito",
            FilterKind = DashboardFilterKind.Cognito,
            FloridaCountyOptions = FloridaCounties,
            MajorOptions = rows
                .Select(applicant => applicant.MajorOfChoice)
                .Where(major => !string.IsNullOrWhiteSpace(major))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(major => major, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            SummaryText = "This sample summary highlights the overall activity in the Cognito data. The available information suggests steady participation, with changes in engagement across the reporting period.",
            SummaryTrends = SummaryTrends,
            Table = new DashboardTableViewModel
            {
                Columns = ["Applicant Name", "School Location", "County", "Major of Choice"],
                Rows = rows.Select(applicant => (IReadOnlyList<string>)new[]
                {
                    applicant.ApplicantName,
                    applicant.SchoolLocation,
                    applicant.County,
                    applicant.MajorOfChoice
                }).ToList()
            },
            Charts = charts
        };
    }

    private static DashboardChartViewModel CreateCognitoChart(
        string id,
        string title,
        IReadOnlyList<(string Label, decimal Count)> aggregates) => new()
    {
        Id = id,
        Title = title,
        Type = "bar",
        Labels = aggregates.Select(item => item.Label).ToList(),
        Series =
        [
            new DashboardSeriesViewModel
            {
                Label = "Applicants",
                Values = aggregates.Select(item => item.Count).ToList()
            }
        ]
    };
}
