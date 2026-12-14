namespace MBBSFMetricsDashboard.Models;

public enum EditableFieldKind
{
    Text,
    Number,
    Textarea
}

public class EditDataViewModel
{
    public string DatasetId { get; set; } = string.Empty;
    public string DatasetName { get; set; } = string.Empty;
    public string StateSource { get; set; } = string.Empty;
    public IReadOnlyList<EditableFieldDefinitionViewModel> Columns { get; set; } = [];
    public List<EditableRowViewModel> Rows { get; set; } = [];

    // When this is true the client has marked which rows changed, so untouched
    // existing rows can be skipped. When false (for example, a no-JavaScript
    // form post) every existing row is treated as changed.
    public bool TracksDirtyRows { get; set; }
}

public class EditableFieldDefinitionViewModel
{
    public string Name { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public EditableFieldKind Kind { get; init; } = EditableFieldKind.Text;
    public bool IsRequired { get; init; } = true;
    public int MaxLength { get; init; } = 200;
    public double? NumberMin { get; init; }
    public double? NumberMax { get; init; }
    public string? NumberStep { get; init; }
}

public class EditableRowViewModel
{
    // The database id for existing rows, or a "new-<guid>" key for staged rows.
    public string Key { get; set; } = string.Empty;
    public int DatabaseId { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsDirty { get; set; }
    public List<EditableFieldViewModel> Fields { get; set; } = [];
}

public class EditableFieldViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

// Compact payload used by the JSON save endpoint. Only changed, new, and
// deleted rows are sent, so the request does not grow with the dataset size.
public class EditSaveRequest
{
    public string DatasetId { get; set; } = string.Empty;
    public List<EditSaveRow> Rows { get; set; } = [];
}

public class EditSaveRow
{
    public string Key { get; set; } = string.Empty;
    public int DatabaseId { get; set; }
    public bool IsDeleted { get; set; }
    public List<string> Values { get; set; } = [];
}
