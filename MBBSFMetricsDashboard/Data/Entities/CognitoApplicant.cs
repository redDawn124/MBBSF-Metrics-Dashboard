using System.ComponentModel.DataAnnotations;

namespace MBBSFMetricsDashboard.Data;

public sealed class CognitoApplicant
{
    public int Id { get; set; }

    [MaxLength(200)]
    public string ApplicantName { get; set; } = "";

    [MaxLength(300)]
    public string SchoolLocation { get; set; } = "";

    // The source spreadsheet calls this "Personal Location"; it holds the county.
    [MaxLength(100)]
    public string County { get; set; } = "";

    [MaxLength(100)]
    public string MajorOfChoice { get; set; } = "";
}
