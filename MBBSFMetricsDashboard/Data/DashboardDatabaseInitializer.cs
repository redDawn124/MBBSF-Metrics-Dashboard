using Microsoft.EntityFrameworkCore;

namespace MBBSFMetricsDashboard.Data;

public static class DashboardDatabaseInitializer
{
    public const string CourseraSource = "Coursera";
    public const string GoogleFormsSource = "GoogleForms";
    public const string CognitoSource = "Cognito";

    public static async Task InitializeAsync(
        IServiceProvider services,
        IHostEnvironment environment,
        CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<DashboardDbContext>();
        var configuration = services.GetRequiredService<IConfiguration>();

        Directory.CreateDirectory(Path.Combine(environment.ContentRootPath, "App_Data"));

        await db.Database.MigrateAsync(cancellationToken);

        var seedSampleData = configuration.GetValue("SeedSampleData", environment.IsDevelopment());
        if (!seedSampleData)
        {
            return;
        }

        var changed = false;

        if (await NeedsSeedingAsync(db, CourseraSource, db.CourseraRecords, cancellationToken))
        {
            db.CourseraRecords.AddRange(SampleDashboardData.Coursera);
            db.DatasetStates.Add(new DatasetState
            {
                Source = CourseraSource,
                IsSampleData = true,
                RowCount = SampleDashboardData.Coursera.Count
            });
            changed = true;
        }

        if (await NeedsSeedingAsync(db, GoogleFormsSource, db.GoogleFormsContacts, cancellationToken))
        {
            db.GoogleFormsContacts.AddRange(SampleDashboardData.GoogleForms);
            db.DatasetStates.Add(new DatasetState
            {
                Source = GoogleFormsSource,
                IsSampleData = true,
                RowCount = SampleDashboardData.GoogleForms.Count
            });
            changed = true;
        }

        if (await NeedsSeedingAsync(db, CognitoSource, db.CognitoApplicants, cancellationToken))
        {
            db.CognitoApplicants.AddRange(SampleDashboardData.Cognito);
            db.DatasetStates.Add(new DatasetState
            {
                Source = CognitoSource,
                IsSampleData = true,
                RowCount = SampleDashboardData.Cognito.Count
            });
            changed = true;
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    // Seed only when the source has never been initialized and has no rows.
    // Once an import marks the source as imported, sample data never returns.
    private static async Task<bool> NeedsSeedingAsync<TEntity>(
        DashboardDbContext db,
        string source,
        DbSet<TEntity> rows,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var hasState = await db.DatasetStates
            .AnyAsync(state => state.Source == source, cancellationToken);

        return !hasState && !await rows.AnyAsync(cancellationToken);
    }
}
