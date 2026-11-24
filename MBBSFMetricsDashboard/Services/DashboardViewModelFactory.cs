using System.Globalization;
using MBBSFMetricsDashboard.Data;
using MBBSFMetricsDashboard.Models;

namespace MBBSFMetricsDashboard.Services;

// Pure mapper: the rows now come from SQLite via DashboardViewModelService.
public static class DashboardViewModelFactory
{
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

    private static readonly string[] Majors =
    [
        "Accounting", "Biology", "Business", "Computer Science", "Education", "Engineering",
        "Health Sciences", "Nursing", "Psychology", "Undecided"
    ];

    private static readonly IReadOnlyList<string> CognitoSchools =
    [
        "Miami Senior High School", "Coral Gables Senior High School", "Dillard High School",
        "William T. Dwyer High School", "Edgewater High School", "Plant High School",
        "Seminole High School", "Buchholz High School"
    ];

    private static readonly IReadOnlyList<string> SummaryTrends =
    [
        "Participation may vary over time; compare activity across reporting periods.",
        "Some groups may show higher engagement than others.",
        "Review these sample trends alongside the underlying data before drawing conclusions."
    ];

    public static DashboardViewModel Create(
        bool canEdit,
        IReadOnlyList<CourseraRecord> courseraRows,
        IReadOnlyList<GoogleFormsContact> googleFormsRows,
        IReadOnlyList<CognitoApplicant> cognitoRows)
    {
        return new DashboardViewModel
        {
            CanEdit = canEdit,
            Sources =
            [
                CreateCourseraSource(courseraRows),
                CreateGoogleFormsSource(googleFormsRows),
                CreateCognitoSource(cognitoRows)
            ]
        };
    }

    private static MetricSourceViewModel CreateCourseraSource(IReadOnlyList<CourseraRecord> rows)
    {
        var completionByStudentCourse = rows
            .GroupBy(row => (Student: row.StudentName, Course: row.CourseName))
            .Select(group => (
                Student: group.Key.Student,
                Course: group.Key.Course,
                Completion: group.Average(row => (decimal)row.CompletionPercent)))
            .ToList();

        return new MetricSourceViewModel
        {
            Name = "Coursera",
            Id = "coursera",
            FilterKind = DashboardFilterKind.Coursera,
            CourseraSortOptions =
            [
                new() { Value = "student-name-ascending", Text = "Student Name (A–Z)", IsDefault = true },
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
                    Labels = completionByStudentCourse.Select(item => item.Student).ToList(),
                    SubLabels = completionByStudentCourse.Select(item => item.Course).ToList(),
                    MaxValue = 100m,
                    Series =
                    [
                        new DashboardSeriesViewModel
                        {
                            Label = "Completion %",
                            Values = completionByStudentCourse.Select(item => item.Completion).ToList()
                        }
                    ]
                }
            ]
        };
    }

    private static MetricSourceViewModel CreateGoogleFormsSource(IReadOnlyList<GoogleFormsContact> rows)
    {
        var contactsByStudent = rows
            .GroupBy(contact => contact.MenteeName)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .ToList();

        var contactsByMethod = rows
            .GroupBy(contact => contact.CommunicationMethod)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .ToList();

        return new MetricSourceViewModel
        {
            Name = "Google Forms",
            Id = "google-forms",
            FilterKind = DashboardFilterKind.GoogleForms,
            MentorOptions = ["Mentor 1", "Mentor 2", "Mentor 3", "Mentor 4", "Mentor 5"],
            CommunicationMethodOptions =
            [
                new() { Value = "text-message", Text = "Text message" },
                new() { Value = "email", Text = "Email" },
                new() { Value = "in-person", Text = "In-person" }
            ],
            SummaryText = "This sample summary highlights the overall activity in the Google Forms data. The available information suggests steady participation, with changes in engagement across the reporting period.",
            SummaryTrends = SummaryTrends,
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
            Charts =
            [
                new DashboardChartViewModel
                {
                    Id = "google-forms-communication-chart",
                    Title = "Communication Methods Used",
                    Type = "pie",
                    Labels = contactsByMethod.Select(contact => contact.Label).ToList(),
                    Series =
                    [
                        new DashboardSeriesViewModel
                        {
                            Label = "Total",
                            Values = contactsByMethod.Select(contact => contact.Count).ToList()
                        }
                    ]
                },
                new DashboardChartViewModel
                {
                    Id = "google-forms-mentor-contacts-chart",
                    Title = "Mentor Contacts by Student",
                    Type = "bar",
                    Labels = contactsByStudent.Select(contact => contact.Label).ToList(),
                    Series =
                    [
                        new DashboardSeriesViewModel
                        {
                            Label = "Mentor contacts",
                            Values = contactsByStudent.Select(contact => contact.Count).ToList()
                        }
                    ]
                }
            ]
        };
    }

    private static MetricSourceViewModel CreateCognitoSource(IReadOnlyList<CognitoApplicant> rows)
    {
        var applicantsByCounty = rows
            .GroupBy(applicant => applicant.County)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .ToList();

        var applicantsByMajor = rows
            .GroupBy(applicant => applicant.MajorOfChoice)
            .Select(group => (Label: group.Key, Count: (decimal)group.Count()))
            .OrderBy(applicant => Majors.IndexOf(applicant.Label))
            .ToList();

        return new MetricSourceViewModel
        {
            Name = "Cognito",
            Id = "cognito",
            FilterKind = DashboardFilterKind.Cognito,
            FloridaCountyOptions = FloridaCounties,
            SchoolOptions = CognitoSchools,
            MajorOptions = Majors,
            SummaryText = "This sample summary highlights the overall activity in the Cognito data. The available information suggests steady participation, with changes in engagement across the reporting period.",
            SummaryTrends = SummaryTrends,
            Table = new DashboardTableViewModel
            {
                Columns = ["Applicant Name", "School Location", "Personal Location", "Major of Choice"],
                Rows = rows.Select(applicant => (IReadOnlyList<string>)new[]
                {
                    applicant.ApplicantName,
                    applicant.SchoolLocation,
                    applicant.County,
                    applicant.MajorOfChoice
                }).ToList()
            },
            Charts =
            [
                new DashboardChartViewModel
                {
                    Id = "cognito-major-chart",
                    Title = "Applicants by Major of Choice",
                    Type = "bar",
                    Labels = applicantsByMajor.Select(applicant => applicant.Label).ToList(),
                    Series =
                    [
                        new DashboardSeriesViewModel
                        {
                            Label = "Applicants",
                            Values = applicantsByMajor.Select(applicant => applicant.Count).ToList()
                        }
                    ]
                },
                new DashboardChartViewModel
                {
                    Id = "cognito-county-chart",
                    Title = "Applicants by County",
                    Type = "bar",
                    Labels = applicantsByCounty.Select(county => county.Label).ToList(),
                    Series =
                    [
                        new DashboardSeriesViewModel
                        {
                            Label = "Applicants",
                            Values = applicantsByCounty.Select(county => county.Count).ToList()
                        }
                    ]
                }
            ]
        };
    }
}
