using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MBBSFMetricsDashboard.Data;

// Used by `dotnet ef` so migrations do not need to start the web application.
public sealed class DashboardDbContextFactory : IDesignTimeDbContextFactory<DashboardDbContext>
{
    public DashboardDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DashboardDbContext>()
            .UseSqlite("Data Source=App_Data/mbbsf.db")
            .Options;

        return new DashboardDbContext(options);
    }
}
