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
        string? courseraCourse,
        string courseraSort,
        string activeTabId)
    {
        return new DashboardViewModel
        {
            CanEdit = canEdit,
            ActiveTabId = activeTabId,
            Sources =
            [
                CreateCourseraSource(courseraRows, courseraCourse, courseraSort),
                CreateGoogleFormsSource(googleFormsRows, googleFormsRows, null, null, null),
                CreateCognitoSource(cognitoRows)
            ]
        };
    }

    private sealed record CourseraStudentCourseMetrics(string Student, decimal Hours, decimal Completion);

    public static MetricSourceViewModel CreateCourseraSource(
        IReadOnlyList<CourseraRecord> allRows,
        string? selectedCourse,
        string courseraSort)
    {
        var courseOptions = allRows
            .Select(row => row.CourseName.Trim())
            .Where(course => course.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(course => course, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var canonicalCourse = selectedCourse is null
            ? courseOptions.FirstOrDefault()
            : courseOptions.FirstOrDefault(course => string.Equals(course, selectedCourse.Trim(), StringComparison.OrdinalIgnoreCase));
        var rows = canonicalCourse is null
            ? []
            : allRows.Where(row => string.Equals(row.CourseName.Trim(), canonicalCourse, StringComparison.OrdinalIgnoreCase)).ToList();
        var students = rows
            .GroupBy(row => row.StudentName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new CourseraStudentCourseMetrics(
                group.OrderBy(row => row.StudentName, StringComparer.Ordinal).First().StudentName.Trim(),
                group.Average(row => (decimal)row.HoursSpent),
                group.Average(row => (decimal)row.CompletionPercent)));
        var orderedStudents = courseraSort switch
        {
            "total-hours-ascending" => students.OrderBy(item => item.Hours).ThenBy(item => item.Student, StringComparer.OrdinalIgnoreCase),
            "total-hours-descending" => students.OrderByDescending(item => item.Hours).ThenBy(item => item.Student, StringComparer.OrdinalIgnoreCase),
            "completion-ascending" => students.OrderBy(item => item.Completion).ThenBy(item => item.Student, StringComparer.OrdinalIgnoreCase),
            "completion-descending" => students.OrderByDescending(item => item.Completion).ThenBy(item => item.Student, StringComparer.OrdinalIgnoreCase),
            _ => students.OrderBy(item => item.Student, StringComparer.OrdinalIgnoreCase)
        };
        var chartItems = orderedStudents.ToList();
        var kpis = chartItems.Count == 0
            ? new CourseraKpiViewModel()
            : new CourseraKpiViewModel
            {
                StudentsEnrolled = chartItems.Count,
                AverageCompletion = chartItems.Average(item => item.Completion),
                AverageHoursSpent = chartItems.Average(item => item.Hours)
            };

        return new MetricSourceViewModel
        {
            Name = "Coursera",
            Id = "coursera",
            FilterKind = DashboardFilterKind.Coursera,
            CourseraCourseOptions = courseOptions,
            SelectedCourseraCourse = canonicalCourse ?? string.Empty,
            SelectedCourseraSort = courseraSort,
            CourseraSortOptions =
            [
                new() { Value = DefaultCourseraSort, Text = "Student Name (A–Z)" },
                new() { Value = "total-hours-ascending", Text = "Total Hours (Ascending)" },
                new() { Value = "total-hours-descending", Text = "Total Hours (Descending)" },
                new() { Value = "completion-ascending", Text = "Completion % (Ascending)" },
                new() { Value = "completion-descending", Text = "Completion % (Descending)" }
            ],
            CourseraKpis = kpis,
            Summary = CreateCourseraSummary(canonicalCourse, chartItems),
            Table = new DashboardTableViewModel
            {
                Columns = ["Student Name", "Hours Spent", "Completion Percentage"],
                Rows = chartItems.Select(item => (IReadOnlyList<string>)new[]
                {
                    item.Student,
                    item.Hours.ToString("0.##", CultureInfo.InvariantCulture),
                    $"{item.Completion.ToString("0.##", CultureInfo.InvariantCulture)}%"
                }).ToList()
            },
            Charts = chartItems.Count == 0 ? [] :
            [
                new DashboardChartViewModel
                {
                    Id = "coursera-completion-chart",
                    Title = "Completion Percentage by Student",
                    Type = "bar",
                    Labels = chartItems.Select(item => item.Student).ToList(),
                    MaxValue = 100m,
                    Series =
                    [
                        new DashboardSeriesViewModel
                        {
                            Label = "Completion Percentage",
                            Values = chartItems.Select(item => item.Completion).ToList()
                        }
                    ]
                }
            ]
        };
    }

    private const string CanonicalBrendaHudsonMentor = "Dr. Brenda Boston-Hudson";

    public static string NormalizeGoogleFormsMentor(string mentor)
    {
        var compactName = new string(mentor.Where(char.IsLetterOrDigit).ToArray());
        return string.Equals(compactName, "DrBrendaBostonHudson", StringComparison.OrdinalIgnoreCase)
            ? CanonicalBrendaHudsonMentor
            : mentor.Trim();
    }

    public static IReadOnlyList<string> GoogleFormsMentorMatchValues(string mentor)
    {
        if (string.Equals(NormalizeGoogleFormsMentor(mentor), CanonicalBrendaHudsonMentor, StringComparison.OrdinalIgnoreCase))
        {
            return [
                "Dr. Brenda Boston-Hudson",
                "Dr. Brenda Boston Hudson",
                "Dr Brenda Boston-Hudson",
                "Dr Brenda Boston Hudson"
            ];
        }

        return [mentor.Trim()];
    }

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
            .GroupBy(contact => NormalizeGoogleFormsMentor(contact.MentorName), StringComparer.OrdinalIgnoreCase)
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
                .Select(contact => NormalizeGoogleFormsMentor(contact.MentorName))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            CommunicationMethodOptions = allRows
                .Select(contact => contact.CommunicationMethod.Trim())
                .Where(method => !string.IsNullOrWhiteSpace(method))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(method => method, StringComparer.OrdinalIgnoreCase)
                .Select(method => new DashboardOptionViewModel { Value = method, Text = method })
                .ToList(),
            Summary = CreateGoogleFormsSummary(rows),
            Kpis = new GoogleFormsKpiViewModel
            {
                TotalInteractions = rows.Count,
                UniqueMentors = rows.Select(contact => NormalizeGoogleFormsMentor(contact.MentorName)).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                UniqueMentees = rows.Select(contact => contact.MenteeName).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            },
            Table = new DashboardTableViewModel
            {
                Columns = ["Mentee Name", "Mentor Name", "Communication Method", "Additional Notes"],
                TruncateColumnIndex = 3,
                Rows = rows.Select(contact => (IReadOnlyList<string>)new[]
                {
                    contact.MenteeName,
                    NormalizeGoogleFormsMentor(contact.MentorName),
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
            Summary = CreateCognitoSummary(rows),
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

    private static DashboardSummaryViewModel CreateCourseraSummary(
        string? selectedCourse,
        IReadOnlyList<CourseraStudentCourseMetrics> students)
    {
        if (selectedCourse is null || students.Count == 0)
        {
            return new DashboardSummaryViewModel();
        }

        var averageCompletion = students.Average(student => student.Completion);
        var averageHours = students.Average(student => student.Hours);
        var below75Count = students.Count(student => student.Completion < 75m);
        var highHoursLowCompletionCount = students.Count(student =>
            student.Hours > averageHours && student.Completion < 50m);
        var engagement = averageCompletion >= 75m ? "high" : averageCompletion >= 50m ? "moderate" : "low";

        return new DashboardSummaryViewModel
        {
            HasData = true,
            Overview = $"The selected course, {selectedCourse}, has {students.Count:N0} enrolled students in the current dataset. Average completion is {averageCompletion:N1}% and average time spent is {averageHours:N1} hours per student. Overall completion indicates {engagement} course engagement.",
            KeyMetrics =
            [
                $"Selected course: {selectedCourse}",
                $"Students enrolled: {students.Count:N0}",
                $"Average completion: {averageCompletion:N1}%",
                $"Average hours spent: {averageHours:N1}"
            ],
            Trends =
            [
                $"{below75Count:N0} of {students.Count:N0} students ({(decimal)below75Count / students.Count:P0}) are below 75% completion.",
                $"Average engagement is {engagement}, based on {averageCompletion:N1}% average completion.",
                $"{highHoursLowCompletionCount:N0} students have above-average hours spent and completion below 50%."
            ]
        };
    }

    private static DashboardSummaryViewModel CreateGoogleFormsSummary(IReadOnlyList<GoogleFormsContact> rows)
    {
        if (rows.Count == 0)
        {
            return new DashboardSummaryViewModel();
        }

        var interactionsByMethod = rows
            .GroupBy(contact => contact.CommunicationMethod, StringComparer.OrdinalIgnoreCase)
            .Select(group => (Method: group.Key, Count: group.Count()))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Method, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var interactionsByMentor = rows
            .GroupBy(contact => NormalizeGoogleFormsMentor(contact.MentorName), StringComparer.OrdinalIgnoreCase)
            .Select(group => (Mentor: group.Key, Count: group.Count()))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Mentor, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var interactionsByMentee = rows
            .GroupBy(contact => contact.MenteeName, StringComparer.OrdinalIgnoreCase)
            .Select(group => (Mentee: group.Key, Count: group.Count()))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Mentee, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var uniqueMentors = rows
            .Select(contact => NormalizeGoogleFormsMentor(contact.MentorName))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        var uniqueMentees = interactionsByMentee.Count;
        var mostUsedMethod = interactionsByMethod[0];
        var highestMentee = interactionsByMentee[0];

        return new DashboardSummaryViewModel
        {
            HasData = true,
            Overview = $"The current Google Forms view contains {rows.Count:N0} contact records involving {uniqueMentors:N0} mentors and {uniqueMentees:N0} mentees. {mostUsedMethod.Method} is the most frequently recorded communication method, with {mostUsedMethod.Count:N0} interactions. The highest interaction count for a mentee is {highestMentee.Count:N0}, recorded for {highestMentee.Mentee}.",
            KeyMetrics =
            [
                $"Total interactions: {rows.Count:N0}",
                $"Unique mentors: {uniqueMentors:N0}",
                $"Unique mentees: {uniqueMentees:N0}",
                $"Average interactions per mentee: {(decimal)rows.Count / uniqueMentees:N1}",
                $"Most common communication method: {mostUsedMethod.Method} ({mostUsedMethod.Count:N0})"
            ],
            Trends =
            [
                $"Most-used method accounts for {(decimal)mostUsedMethod.Count / rows.Count:P0} of visible interactions.",
                $"{highestMentee.Mentee} has the most visible interactions ({highestMentee.Count:N0})."
            ]
        };
    }

    private static DashboardSummaryViewModel CreateCognitoSummary(IReadOnlyList<CognitoApplicant> rows)
    {
        if (rows.Count == 0)
        {
            return new DashboardSummaryViewModel();
        }

        var applicantsByMajor = rows
            .GroupBy(applicant => applicant.MajorOfChoice, StringComparer.OrdinalIgnoreCase)
            .Select(group => (Major: group.Key, Count: group.Count()))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Major, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var applicantsByCounty = rows
            .GroupBy(applicant => applicant.County, StringComparer.OrdinalIgnoreCase)
            .Select(group => (County: group.Key, Count: group.Count()))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.County, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var uniqueSchools = rows.Select(applicant => applicant.SchoolLocation)
            .Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var topMajor = applicantsByMajor[0];
        var topCounty = applicantsByCounty[0];

        return new DashboardSummaryViewModel
        {
            HasData = true,
            Overview = $"The current Cognito view contains {rows.Count:N0} applicants from {applicantsByCounty.Count:N0} counties and {uniqueSchools:N0} schools. {topMajor.Major} is the most frequently selected major, with {topMajor.Count:N0} applicants. {topCounty.County} has the most applicants in the current view ({topCounty.Count:N0}).",
            KeyMetrics =
            [
                $"Applicants: {rows.Count:N0}",
                $"Counties represented: {applicantsByCounty.Count:N0}",
                $"Schools represented: {uniqueSchools:N0}",
                $"Majors represented: {applicantsByMajor.Count:N0}",
                $"Most common major: {topMajor.Major} ({topMajor.Count:N0})"
            ],
            Trends =
            [
                $"{topMajor.Major} represents {(decimal)topMajor.Count / rows.Count:P0} of visible applicants.",
                $"{topCounty.County} contributes the most applicants ({topCounty.Count:N0}) to this view."
            ]
        };
    }
}
