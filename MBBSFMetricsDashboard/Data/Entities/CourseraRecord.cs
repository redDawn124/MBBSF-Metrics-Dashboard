using System.ComponentModel.DataAnnotations;

namespace MBBSFMetricsDashboard.Data;

public sealed class CourseraRecord
{
    public int Id { get; set; }

    [MaxLength(200)]
    public string StudentName { get; set; } = "";

    [MaxLength(100)]
    public string CourseName { get; set; } = "";

    public double HoursSpent { get; set; }

    public int CompletionPercent { get; set; }
}
