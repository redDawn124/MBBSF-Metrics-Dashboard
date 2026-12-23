using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MBBSFMetricsDashboard.Data;
using MBBSFMetricsDashboard.Models;

namespace MBBSFMetricsDashboard.Services;

// Reads and writes the raw rows behind the dashboard for the admin edit view.
public sealed class DashboardDataEditService(DashboardDbContext db, IConfiguration configuration)
{
    private const int DefaultPageSize = 100;
    private const int MaxPageSize = 500;
    // Hard cap so a single save cannot post an unbounded number of changed rows.
    private readonly int _maxSaveRows = Math.Clamp(configuration.GetValue("EditData:MaxSaveRows", 500), 1, 5000);

    private sealed record DatasetDefinition(string Name, string StateSource,
        IReadOnlyList<EditableFieldDefinitionViewModel> Fields);

    private static readonly IReadOnlyDictionary<string, DatasetDefinition> Definitions =
        new Dictionary<string, DatasetDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["coursera"] = new("Coursera", DashboardDatabaseInitializer.CourseraSource,
            [
                new() { Name = "StudentName", Label = "Student Name", MaxLength = 200 },
                new() { Name = "CourseName", Label = "Course Name/ID", MaxLength = 100 },
                new() { Name = "HoursSpent", Label = "Hours Spent", Kind = EditableFieldKind.Number,
                        NumberMin = 0, NumberStep = "0.01" },
                new() { Name = "CompletionPercent", Label = "Completion %", Kind = EditableFieldKind.Number,
                        NumberMin = 0, NumberMax = 100, NumberStep = "1" }
            ]),
            ["google-forms"] = new("Google Forms", DashboardDatabaseInitializer.GoogleFormsSource,
            [
                new() { Name = "MenteeName", Label = "Mentee Name", MaxLength = 200 },
                new() { Name = "MentorName", Label = "Mentor Name", MaxLength = 200 },
                new() { Name = "CommunicationMethod", Label = "Communication Method", MaxLength = 50 },
                new() { Name = "AdditionalNotes", Label = "Additional Notes", Kind = EditableFieldKind.Textarea,
                        IsRequired = false, MaxLength = 4000 }
            ]),
            ["cognito"] = new("Cognito", DashboardDatabaseInitializer.CognitoSource,
            [
                new() { Name = "ApplicantName", Label = "Applicant Name", MaxLength = 200 },
                new() { Name = "SchoolLocation", Label = "School Location", MaxLength = 300 },
                new() { Name = "County", Label = "Personal Location", MaxLength = 100 },
                new() { Name = "MajorOfChoice", Label = "Major of Choice", MaxLength = 100 }
            ])
        };

    public static EditDataViewModel? CreateShell(string? datasetId)
    {
        if (datasetId is null || !Definitions.TryGetValue(datasetId, out var definition)) return null;
        return new EditDataViewModel
        {
            DatasetId = datasetId,
            DatasetName = definition.Name,
            StateSource = definition.StateSource,
            Columns = definition.Fields
        };
    }

    public static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
    {
        var size = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);
        var p = page <= 0 ? 1 : page;
        return (p, size);
    }

    public async Task<EditDataViewModel?> BuildAsync(string? datasetId, int page = 1, int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var model = CreateShell(datasetId);
        if (model is null) return null;

        var (p, size) = NormalizePaging(page, pageSize);
        model.Page = p;
        model.PageSize = size;

        var state = await db.DatasetStates.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Source == model.StateSource, cancellationToken);
        model.Version = state?.Version ?? 0;

        var total = await CountAsync(datasetId!, cancellationToken);
        model.TotalRows = total;
        var totalPages = model.TotalPages;
        if (model.Page > totalPages) model.Page = totalPages;
        var skip = (model.Page - 1) * model.PageSize;

        model.Rows = datasetId!.ToLowerInvariant() switch
        {
            "coursera" => (await db.CourseraRecords.AsNoTracking()
                                .OrderBy(row => row.StudentName).ThenBy(row => row.CourseName).ThenBy(row => row.Id)
                                .Skip(skip).Take(model.PageSize)
                                .ToListAsync(cancellationToken))
                .Select(row => ToRow(row.Id, model.Columns,
                    row.StudentName, row.CourseName,
                    row.HoursSpent.ToString("0.##", CultureInfo.InvariantCulture),
                    row.CompletionPercent.ToString(CultureInfo.InvariantCulture)))
                .ToList(),
            "google-forms" => (await db.GoogleFormsContacts.AsNoTracking()
                                    .OrderBy(row => row.MenteeName).ThenBy(row => row.MentorName).ThenBy(row => row.Id)
                                    .Skip(skip).Take(model.PageSize)
                                    .ToListAsync(cancellationToken))
                .Select(row => ToRow(row.Id, model.Columns,
                    row.MenteeName, row.MentorName, row.CommunicationMethod, row.AdditionalNotes))
                .ToList(),
            "cognito" => (await db.CognitoApplicants.AsNoTracking()
                               .OrderBy(row => row.ApplicantName).ThenBy(row => row.Id)
                               .Skip(skip).Take(model.PageSize)
                               .ToListAsync(cancellationToken))
                .Select(row => ToRow(row.Id, model.Columns,
                    row.ApplicantName, row.SchoolLocation, row.County, row.MajorOfChoice))
                .ToList(),
            _ => []
        };

        return model;
    }

    public async Task<EditPageResponse?> GetPageAsync(string? datasetId, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var model = await BuildAsync(datasetId, page, pageSize, cancellationToken);
        if (model is null) return null;
        return new EditPageResponse
        {
            DatasetId = model.DatasetId,
            DatasetName = model.DatasetName,
            Page = model.Page,
            PageSize = model.PageSize,
            TotalRows = model.TotalRows,
            TotalPages = model.TotalPages,
            Version = model.Version,
            Rows = model.Rows.Select(row => new EditPageRow
            {
                Key = row.Key,
                DatabaseId = row.DatabaseId,
                Values = row.Fields.Select(field => field.Value).ToList()
            }).ToList()
        };
    }

    public async Task<SaveResult> SaveAsync(EditDataViewModel model, CancellationToken cancellationToken = default)
    {
        var shell = CreateShell(model.DatasetId);
        if (shell is null) return SaveResult.Failed("Unknown dataset.");

        // Phase 4: bound the number of changed rows per save request.
        if (model.Rows.Count > _maxSaveRows)
            return SaveResult.Failed($"Too many rows in one save ({model.Rows.Count}). Save at most {_maxSaveRows} changed rows at a time.");

        var columns = shell.Columns;
        var errors = new List<EditFieldError>();
        var rowsToApply = new List<ParsedRow>();
        var idsToDelete = new HashSet<int>();

        for (var rowIndex = 0; rowIndex < model.Rows.Count; rowIndex++)
        {
            var row = model.Rows[rowIndex];
            if (row.IsDeleted)
            {
                if (row.DatabaseId > 0) idsToDelete.Add(row.DatabaseId);
                continue;
            }

            // When the client tracks changes we can skip untouched existing rows
            // entirely: no validation pass and no database read.
            if (model.TracksDirtyRows && row.DatabaseId > 0 && !row.IsDirty) continue;

            // Fields are bound by column position; the view no longer posts names.
            var values = new string[columns.Count];
            for (var fieldIndex = 0; fieldIndex < columns.Count; fieldIndex++)
            {
                values[fieldIndex] = fieldIndex < row.Fields.Count
                    ? row.Fields[fieldIndex].Value ?? string.Empty
                    : string.Empty;
            }

            var rowHasError = false;
            for (var fieldIndex = 0; fieldIndex < columns.Count; fieldIndex++)
            {
                var column = columns[fieldIndex];
                var value = values[fieldIndex].Trim();

                if (value.Length == 0)
                {
                    if (column.IsRequired)
                    {
                        errors.Add(new EditFieldError(rowIndex, fieldIndex, $"{column.Label} is required."));
                        rowHasError = true;
                    }
                    continue;
                }

                if (column.Kind == EditableFieldKind.Number)
                {
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                    {
                        errors.Add(new EditFieldError(rowIndex, fieldIndex, $"{column.Label} must be a number."));
                        rowHasError = true;
                        continue;
                    }

                    if (column.NumberMin is not null && number < column.NumberMin ||
                        column.NumberMax is not null && number > column.NumberMax)
                    {
                        var range = column.NumberMax is not null
                            ? $"between {column.NumberMin} and {column.NumberMax}"
                            : $"{column.NumberMin} or more";
                        errors.Add(new EditFieldError(rowIndex, fieldIndex, $"{column.Label} must be {range}."));
                        rowHasError = true;
                    }

                    if (column.NumberStep == "1" && number != Math.Truncate(number))
                    {
                        errors.Add(new EditFieldError(rowIndex, fieldIndex, $"{column.Label} must be a whole number."));
                        rowHasError = true;
                    }
                }
                else if (value.Length > column.MaxLength)
                {
                    errors.Add(new EditFieldError(rowIndex, fieldIndex,
                        $"{column.Label} must be {column.MaxLength} characters or fewer."));
                    rowHasError = true;
                }
            }

            if (!rowHasError) rowsToApply.Add(new ParsedRow(row.DatabaseId, values, row.Key));
        }

        if (errors.Count > 0) return SaveResult.Failed(errors);

        // Nothing changed: skip the transaction and the state update entirely.
        if (idsToDelete.Count == 0 && rowsToApply.Count == 0) return SaveResult.Succeeded();

        var key = model.DatasetId.ToLowerInvariant();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Phase 4: optimistic concurrency. A stale/missing version is rejected.
        var state = await db.DatasetStates.FirstOrDefaultAsync(s => s.Source == shell.StateSource, cancellationToken);
        if (state is null)
        {
            // Create state row if missing (legacy DB) so versioning works going forward.
            var count = await CountAsync(key, cancellationToken);
            state = new DatasetState { Source = shell.StateSource, RowCount = count, Version = 0 };
            db.DatasetStates.Add(state);
            await db.SaveChangesAsync(cancellationToken);
        }
        if (model.Version != state.Version)
        {
            await transaction.RollbackAsync(cancellationToken);
            return SaveResult.Conflict($"This dataset was changed by someone else (your version {model.Version}, current {state.Version}). Reload the page to see the latest data, then re-apply your changes.");
        }

        var rowCount = await CountAsync(key, cancellationToken);

        var deletedCount = 0;
        if (idsToDelete.Count > 0)
        {
            deletedCount = key switch
            {
                "coursera" => await db.CourseraRecords.Where(row => idsToDelete.Contains(row.Id))
                    .ExecuteDeleteAsync(cancellationToken),
                "google-forms" => await db.GoogleFormsContacts.Where(row => idsToDelete.Contains(row.Id))
                    .ExecuteDeleteAsync(cancellationToken),
                "cognito" => await db.CognitoApplicants.Where(row => idsToDelete.Contains(row.Id))
                    .ExecuteDeleteAsync(cancellationToken),
                _ => 0
            };
        }

        // Load every row that needs updating once per dataset instead of one
        // FindAsync call per row.
        var courseraById = new Dictionary<int, CourseraRecord>();
        var googleFormsById = new Dictionary<int, GoogleFormsContact>();
        var cognitoById = new Dictionary<int, CognitoApplicant>();
        var existingIds = rowsToApply
            .Where(row => !IsNewRow(row))
            .Select(row => row.DatabaseId)
            .ToHashSet();

        if (existingIds.Count > 0)
        {
            switch (key)
            {
                case "coursera":
                    courseraById = await db.CourseraRecords
                        .Where(row => existingIds.Contains(row.Id))
                        .ToDictionaryAsync(row => row.Id, cancellationToken);
                    break;
                case "google-forms":
                    googleFormsById = await db.GoogleFormsContacts
                        .Where(row => existingIds.Contains(row.Id))
                        .ToDictionaryAsync(row => row.Id, cancellationToken);
                    break;
                case "cognito":
                    cognitoById = await db.CognitoApplicants
                        .Where(row => existingIds.Contains(row.Id))
                        .ToDictionaryAsync(row => row.Id, cancellationToken);
                    break;
            }
        }

        var insertedCount = 0;
        foreach (var row in rowsToApply)
        {
            var isNew = IsNewRow(row);
            switch (key)
            {
                case "coursera":
                    CourseraRecord coursera;
                    if (isNew)
                    {
                        coursera = new CourseraRecord();
                        db.CourseraRecords.Add(coursera);
                        insertedCount++;
                    }
                    else if (!courseraById.TryGetValue(row.DatabaseId, out coursera!))
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return SaveResult.Failed("A row no longer exists. Reload the page and try again.");
                    }
                    coursera.StudentName = row.Values[0].Trim();
                    coursera.CourseName = row.Values[1].Trim();
                    coursera.HoursSpent = double.Parse(row.Values[2].Trim(), CultureInfo.InvariantCulture);
                    coursera.CompletionPercent = (int)double.Parse(row.Values[3].Trim(), CultureInfo.InvariantCulture);
                    break;

                case "google-forms":
                    GoogleFormsContact contact;
                    if (isNew)
                    {
                        contact = new GoogleFormsContact();
                        db.GoogleFormsContacts.Add(contact);
                        insertedCount++;
                    }
                    else if (!googleFormsById.TryGetValue(row.DatabaseId, out contact!))
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return SaveResult.Failed("A row no longer exists. Reload the page and try again.");
                    }
                    contact.MenteeName = row.Values[0].Trim();
                    contact.MentorName = row.Values[1].Trim();
                    contact.CommunicationMethod = row.Values[2].Trim();
                    contact.AdditionalNotes = row.Values[3].Trim();
                    break;

                case "cognito":
                    CognitoApplicant applicant;
                    if (isNew)
                    {
                        applicant = new CognitoApplicant();
                        db.CognitoApplicants.Add(applicant);
                        insertedCount++;
                    }
                    else if (!cognitoById.TryGetValue(row.DatabaseId, out applicant!))
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return SaveResult.Failed("A row no longer exists. Reload the page and try again.");
                    }
                    applicant.ApplicantName = row.Values[0].Trim();
                    applicant.SchoolLocation = row.Values[1].Trim();
                    applicant.County = row.Values[2].Trim();
                    applicant.MajorOfChoice = row.Values[3].Trim();
                    break;
            }
        }

        // Data rows and dataset state now commit together in a single SaveChanges.
        state.RowCount = rowCount - deletedCount + insertedCount;
        state.Version += 1;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return SaveResult.Conflict("This dataset was changed by someone else while you were saving. Reload the page to see the latest data, then re-apply your changes.");
        }

        return SaveResult.Succeeded(state.Version);
    }

    private async Task<int> CountAsync(string datasetId, CancellationToken cancellationToken)
    {
        return datasetId.ToLowerInvariant() switch
        {
            "coursera" => await db.CourseraRecords.CountAsync(cancellationToken),
            "google-forms" => await db.GoogleFormsContacts.CountAsync(cancellationToken),
            "cognito" => await db.CognitoApplicants.CountAsync(cancellationToken),
            _ => 0
        };
    }

    private static bool IsNewRow(ParsedRow row) =>
        row.DatabaseId <= 0 || row.Key.StartsWith("new-", StringComparison.OrdinalIgnoreCase);

    private static EditableRowViewModel ToRow(int id, IReadOnlyList<EditableFieldDefinitionViewModel> columns,
        params string[] values)
    {
        return new EditableRowViewModel
        {
            Key = id.ToString(CultureInfo.InvariantCulture),
            DatabaseId = id,
            Fields = columns.Select((column, index) => new EditableFieldViewModel
            {
                Name = column.Name,
                Value = index < values.Length ? values[index] : string.Empty
            }).ToList()
        };
    }

    private sealed record ParsedRow(int DatabaseId, string[] Values, string Key);
}

public sealed record EditFieldError(int RowIndex, int FieldIndex, string Message);

public sealed record SaveResult(bool Success, IReadOnlyList<EditFieldError> Errors, string? GeneralError = null,
    bool IsConflict = false, int? NewVersion = null)
{
    public static SaveResult Succeeded(int? newVersion = null) => new(true, [], null, false, newVersion);
    public static SaveResult Failed(IReadOnlyList<EditFieldError> errors) => new(false, errors);
    public static SaveResult Failed(string generalError) => new(false, [], generalError);
    public static SaveResult Conflict(string message) => new(false, [], message, true);
}
