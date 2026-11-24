using System.ComponentModel.DataAnnotations;

namespace MBBSFMetricsDashboard.Data;

public sealed class GoogleFormsContact
{
    public int Id { get; set; }

    [MaxLength(200)]
    public string MenteeName { get; set; } = "";

    [MaxLength(200)]
    public string MentorName { get; set; } = "";

    [MaxLength(50)]
    public string CommunicationMethod { get; set; } = "";

    [MaxLength(4000)]
    public string AdditionalNotes { get; set; } = "";
}
