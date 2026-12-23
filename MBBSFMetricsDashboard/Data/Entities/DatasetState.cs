using System.ComponentModel.DataAnnotations;

namespace MBBSFMetricsDashboard.Data;

public sealed class DatasetState
{
    [MaxLength(50)]
    public string Source { get; set; } = "";

    public bool IsSampleData { get; set; }

    public DateTimeOffset? LastImportedAt { get; set; }

    [MaxLength(260)]
    public string? LastFileName { get; set; }

    public int RowCount { get; set; }

    // Incremented on every successful edit/save. Clients send this back so the
    // server can reject stale writes (Phase 4 concurrency / conflict guard).
    [ConcurrencyCheck]
    public int Version { get; set; }
}
