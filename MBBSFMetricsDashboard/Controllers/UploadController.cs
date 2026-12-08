using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using MBBSFMetricsDashboard.Data;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace MBBSFMetricsDashboard.Controllers;

[Authorize(Roles = "Admin")]
public class UploadController(DashboardDbContext db, ILogger<UploadController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(IFormFile? CourseraFile,
        IFormFile? GoogleFormsFile, IFormFile? CognitoFile)
    {
        if (CourseraFile == null && GoogleFormsFile == null && CognitoFile == null)
        {
            ModelState.AddModelError(string.Empty, "Please select at least one file.");
            return View();
        }

        // Each source is imported in its own transaction.
        await ImportFile(CourseraFile, "Coursera", [".csv"], ImportCoursera);
        await ImportFile(GoogleFormsFile, "Google Forms", [".csv", ".xlsx"], ImportGoogleForms);
        await ImportFile(CognitoFile, "Cognito", [".pdf"], ImportCognito);
        return View();
    }

    private async Task ImportFile(IFormFile? file, string source, string[] extensions,
        Func<IFormFile, Task<string>> import)
    {
        if (file == null) return;

        if (file.Length == 0 || file.Length > 5 * 1024 * 1024 ||
            !extensions.Contains(Path.GetExtension(file.FileName), StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty,
                $"{source}: Select a nonempty {string.Join(" or ", extensions)} file no larger than 5 MB.");
            return;
        }

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync();

            string message = await import(file);

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData[$"{source}Upload"] = message;
        }
        catch (Exception ex)
        {
            db.ChangeTracker.Clear();

            // Do not log uploaded personal information or display raw exceptions.
            logger.LogWarning("Import failed for {Source}: {ErrorType}",
                source, ex.GetType().Name);

            ModelState.AddModelError(string.Empty,
                $"{source}: Import failed. Check the file format and required fields. Existing data was not replaced.");
        }
    }

    // Coursera CSV import
    private async Task<string> ImportCoursera(IFormFile file)
    {
        var rows = ReadTable(file,
            ["Name", "Course", "Estimated Learning Hours", "Overall Progress"],
            ["Email", "Course ID"]);

        var records = new List<CourseraRecord>();
        var uniqueEnrollmentKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int duplicates = 0;

        foreach (var row in rows)
        {
            var studentName = Field(row[0], 200);
            var courseName = Field(row[1], 100);
            var email = row[4].Trim();
            var courseId = row[5].Trim();
            var enrollmentKey = !string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(courseId)
                ? $"email:{email}\u001f{courseId}"
                : $"name:{studentName}\u001f{courseName}";
            if (!uniqueEnrollmentKeys.Add(enrollmentKey))
            {
                duplicates++;
                continue;
            }

            if (!double.TryParse(row[2], NumberStyles.Float,
                CultureInfo.InvariantCulture, out double hours) ||
                !double.IsFinite(hours) || hours < 0 ||
                !decimal.TryParse(row[3], NumberStyles.Number,
                CultureInfo.InvariantCulture, out decimal progress) ||
                progress < 0 || progress > 100)
            {
                throw new InvalidDataException();
            }

            records.Add(new CourseraRecord
            {
                StudentName = studentName,
                CourseName = courseName,
                HoursSpent = hours,
                CompletionPercent = (int)Math.Round(
                    progress, MidpointRounding.AwayFromZero)
            });
        }

        if (records.Count == 0)
            throw new InvalidDataException();

        // Reports are complete snapshots; replace the previous dataset.
        await db.CourseraRecords.ExecuteDeleteAsync();

        db.CourseraRecords.AddRange(records);

        await UpdateState(
            DashboardDatabaseInitializer.CourseraSource,
            file, records.Count);

        return $"Imported {records.Count} unique Coursera enrollments. Skipped {duplicates} duplicate enrollments.";
    }

    // Google Forms CSV and Excel import
    private async Task<string> ImportGoogleForms(IFormFile file)
    {
        var rows = ReadTable(file,
            ["Mentee", "Mentor", "Communication Method", "Notes or other information"]);

        var records = new List<GoogleFormsContact>();
        int skipped = 0;

        foreach (var row in rows)
        {
            if (row.Take(3).Any(string.IsNullOrWhiteSpace))
            {
                skipped++;
                continue;
            }

            records.Add(new GoogleFormsContact
            {
                MenteeName = Field(row[0], 200),
                MentorName = Field(row[1], 200),
                CommunicationMethod = Field(row[2], 50),
                AdditionalNotes = Field(row[3], 4000, false)
            });
        }

        if (records.Count == 0)
            throw new InvalidDataException();

        await db.GoogleFormsContacts.ExecuteDeleteAsync();

        db.GoogleFormsContacts.AddRange(records);

        await UpdateState(
            DashboardDatabaseInitializer.GoogleFormsSource,
            file, records.Count);

        return $"Imported {records.Count} contacts. Skipped {skipped} incomplete rows.";
    }

    // Cognito PDF import
    private async Task<string> ImportCognito(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        using var pdf = PdfDocument.Open(stream);

        string text = string.Join("\n",
            pdf.GetPages().Select(page =>
                ContentOrderTextExtractor.GetText(page)));

        // Match the labels in the supplied scholarship application PDF.
        // Reject unmatched forms rather than saving guessed personal details.
        string name = Capture(text,
            @"(?im)^\s*Name[ \t]*\r?\n\s*([^\r\n]+)\r?\n\s*First\s+Middle\s+Last");

        string major = Capture(text,
            @"(?im)^\s*Intended Major[ \t]*\r?\n\s*([^\r\n]+)");

        string school = Capture(text,
            @"(?im)^\s*Name[ \t]*\r?\n\s*([^\r\n]+)\r?\n\s*Name of College");

        string location = Capture(text,
            @"(?im)^\s*City, State[ \t]*\r?\n\s*([^\r\n]+)\r?\n\s*City, State");

        string county = Capture(text,
            @"(?im)^\s*County[ \t]*\r?\n\s*([^\r\n]+)", false);

        var applicant = new CognitoApplicant
        {
            ApplicantName = Field(name, 200),
            SchoolLocation = Field(school + ", " + location, 300),
            County = Field(county, 100, false),
            MajorOfChoice = Field(major, 100)
        };

        var state = await db.DatasetStates.FindAsync(
            DashboardDatabaseInitializer.CognitoSource);

        // A PDF is one application, not a complete report.
        // Remove sample data only.
        if (state?.IsSampleData == true)
            await db.CognitoApplicants.ExecuteDeleteAsync();

        bool duplicate = await db.CognitoApplicants.AnyAsync(a =>
            a.ApplicantName == applicant.ApplicantName &&
            a.SchoolLocation == applicant.SchoolLocation &&
            a.County == applicant.County &&
            a.MajorOfChoice == applicant.MajorOfChoice);

        if (!duplicate)
            db.CognitoApplicants.Add(applicant);

        int count = await db.CognitoApplicants.CountAsync()
            + (duplicate ? 0 : 1);

        await UpdateState(
            DashboardDatabaseInitializer.CognitoSource,
            file, count);

        return (duplicate
            ? "Matching application already exists."
            : "Imported one application.") +
            (county.Length == 0 ? " County was not provided." : "");
    }

    // Update dataset information for the dashboard
    private async Task UpdateState(string source, IFormFile file, int count)
    {
        var state = await db.DatasetStates.FindAsync(source);

        if (state == null)
        {
            state = new DatasetState
            {
                Source = source
            };

            db.DatasetStates.Add(state);
        }

        state.IsSampleData = false;
        state.LastImportedAt = DateTimeOffset.UtcNow;
        state.LastFileName = Path.GetFileName(file.FileName);
        state.RowCount = count;
    }

    // Extract a field from PDF text
    private static string Capture(string text, string pattern,
        bool required = true)
    {
        var match = Regex.Match(text, pattern);

        if (!match.Success && required)
            throw new InvalidDataException();

        return match.Success
            ? Regex.Replace(match.Groups[1].Value.Trim(), @"\s+", " ")
            : "";
    }

    // Validate imported fields
    private static string Field(string value, int max,
        bool required = true)
    {
        value = value.Trim();

        if ((required && value.Length == 0) || value.Length > max)
            throw new InvalidDataException();

        return value;
    }

    // Read CSV or Excel files using their column headers
    private static List<string[]> ReadTable(IFormFile file,
        string[] requiredHeaders,
        string[]? optionalHeaders = null)
    {
        var raw = new List<string[]>();

        using var stream = file.OpenReadStream();

        if (Path.GetExtension(file.FileName)
            .Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            using var workbook = new XLWorkbook(stream);

            var sheet = workbook.Worksheet(1);

            int width = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;

            foreach (var row in sheet.RowsUsed())
            {
                raw.Add(Enumerable.Range(1, width)
                    .Select(i => row.Cell(i).GetString())
                    .ToArray());
            }
        }
        else
        {
            using var parser = new TextFieldParser(stream);

            parser.SetDelimiters(",");
            parser.HasFieldsEnclosedInQuotes = true;

            while (!parser.EndOfData)
            {
                raw.Add(parser.ReadFields() ?? []);
            }
        }

        if (raw.Count == 0)
            throw new InvalidDataException();

        var headers = raw[0]
            .Select(h => h.Trim().TrimStart('\uFEFF'))
            .ToArray();

        var requiredIndices = requiredHeaders
            .Select(h => Array.FindIndex(headers,
                x => x.Equals(h, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        if (requiredIndices.Any(i => i < 0))
            throw new InvalidDataException();

        var optionalIndices = (optionalHeaders ?? [])
            .Select(h => Array.FindIndex(headers,
                x => x.Equals(h, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        return raw.Skip(1)
            .Where(r => r.Any(v => !string.IsNullOrWhiteSpace(v)))
            .Select(r => requiredIndices.Concat(optionalIndices)
                .Select(i => i >= 0 && i < r.Length ? r[i].Trim() : "")
                .ToArray())
            .ToList();
    }
}