using MBBSFMetricsDashboard.Data;
using MBBSFMetricsDashboard.Models;
using Microsoft.EntityFrameworkCore;

namespace MBBSFMetricsDashboard.Services;

public sealed class DashboardViewModelService(DashboardDbContext db)
{
    public async Task<DashboardViewModel> CreateAsync(bool canEdit, CancellationToken cancellationToken = default)
    {
        var courseraRows = await db.CourseraRecords
            .AsNoTracking()
            .OrderBy(row => row.StudentName)
            .ThenBy(row => row.CourseName)
            .ToListAsync(cancellationToken);

        var googleFormsRows = await db.GoogleFormsContacts
            .AsNoTracking()
            .OrderBy(row => row.MenteeName)
            .ThenBy(row => row.MentorName)
            .ToListAsync(cancellationToken);

        var cognitoRows = await db.CognitoApplicants
            .AsNoTracking()
            .OrderBy(row => row.ApplicantName)
            .ToListAsync(cancellationToken);

        return DashboardViewModelFactory.Create(canEdit, courseraRows, googleFormsRows, cognitoRows);
    }
}
