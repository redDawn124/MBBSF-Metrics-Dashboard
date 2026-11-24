namespace MBBSFMetricsDashboard.Data;

// Temporary fixture rows moved verbatim from DashboardViewModelFactory.
// File uploads will replace these; the seeding guard keeps them from returning.
public static class SampleDashboardData
{
    public static IReadOnlyList<CourseraRecord> Coursera { get; } =
    [
        new() { StudentName = "Alice Johnson", CourseName = "CS101", HoursSpent = 12.5, CompletionPercent = 85 },
        new() { StudentName = "Alice Johnson", CourseName = "CS205", HoursSpent = 8, CompletionPercent = 72 },
        new() { StudentName = "Marcus Lee", CourseName = "BIO110", HoursSpent = 15, CompletionPercent = 95 },
        new() { StudentName = "Priya Patel", CourseName = "MATH201", HoursSpent = 10.5, CompletionPercent = 60 },
        new() { StudentName = "Diego Ramirez", CourseName = "ENG101", HoursSpent = 6.5, CompletionPercent = 40 },
        new() { StudentName = "Sofia Chen", CourseName = "CS101", HoursSpent = 14, CompletionPercent = 88 },
        new() { StudentName = "Jamal Wright", CourseName = "NUR120", HoursSpent = 9, CompletionPercent = 75 },
        new() { StudentName = "Hannah Kim", CourseName = "PSY101", HoursSpent = 11, CompletionPercent = 100 }
    ];

    public static IReadOnlyList<GoogleFormsContact> GoogleForms { get; } =
    [
        new() { MenteeName = "Alex Turner", MentorName = "Mentor 1", CommunicationMethod = "Text message", AdditionalNotes = "Prefers weekly check-ins." },
        new() { MenteeName = "Alex Turner", MentorName = "Mentor 1", CommunicationMethod = "Email", AdditionalNotes = "Requested scholarship resources." },
        new() { MenteeName = "Alex Turner", MentorName = "Mentor 1", CommunicationMethod = "In-person", AdditionalNotes = "Met at the fall kickoff event." },
        new() { MenteeName = "Bianca Ruiz", MentorName = "Mentor 2", CommunicationMethod = "Text message", AdditionalNotes = "Needs help with the FAFSA deadline." },
        new() { MenteeName = "Bianca Ruiz", MentorName = "Mentor 2", CommunicationMethod = "Email", AdditionalNotes = "Shared the college application checklist." },
        new()
        {
            MenteeName = "Carlos Mendez", MentorName = "Mentor 1", CommunicationMethod = "In-person",
            AdditionalNotes = "Interested in engineering programs and asked about internship opportunities, campus visits, and scholarship deadlines for the upcoming academic year."
        },
        new() { MenteeName = "Carlos Mendez", MentorName = "Mentor 1", CommunicationMethod = "Text message", AdditionalNotes = "Confirmed the upcoming campus visit." },
        new() { MenteeName = "Dana Whitfield", MentorName = "Mentor 3", CommunicationMethod = "Email", AdditionalNotes = "Discussing dual enrollment options." },
        new() { MenteeName = "Eli Brooks", MentorName = "Mentor 2", CommunicationMethod = "Text message", AdditionalNotes = "Check-in about course selection." },
        new() { MenteeName = "Fatima Noor", MentorName = "Mentor 3", CommunicationMethod = "In-person", AdditionalNotes = "Reviewed graduation requirements." }
    ];

    public static IReadOnlyList<CognitoApplicant> Cognito { get; } =
    [
        new() { ApplicantName = "Aaliyah Brooks", SchoolLocation = "Miami Senior High School, Miami", County = "Miami-Dade", MajorOfChoice = "Biology" },
        new() { ApplicantName = "Daniel Ortega", SchoolLocation = "Coral Gables Senior High School, Coral Gables", County = "Miami-Dade", MajorOfChoice = "Engineering" },
        new() { ApplicantName = "Maya Thompson", SchoolLocation = "Dillard High School, Fort Lauderdale", County = "Broward", MajorOfChoice = "Nursing" },
        new() { ApplicantName = "Elijah Grant", SchoolLocation = "William T. Dwyer High School, Palm Beach Gardens", County = "Palm Beach", MajorOfChoice = "Business" },
        new() { ApplicantName = "Sofia Ramirez", SchoolLocation = "Edgewater High School, Orlando", County = "Orange", MajorOfChoice = "Psychology" },
        new() { ApplicantName = "Noah Bennett", SchoolLocation = "Plant High School, Tampa", County = "Hillsborough", MajorOfChoice = "Computer Science" },
        new() { ApplicantName = "Layla Hassan", SchoolLocation = "Seminole High School, Sanford", County = "Seminole", MajorOfChoice = "Biology" },
        new() { ApplicantName = "Caleb Foster", SchoolLocation = "Buchholz High School, Gainesville", County = "Alachua", MajorOfChoice = "Undecided" }
    ];
}
