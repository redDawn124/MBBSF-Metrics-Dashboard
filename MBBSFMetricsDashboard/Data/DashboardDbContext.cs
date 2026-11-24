using Microsoft.EntityFrameworkCore;

namespace MBBSFMetricsDashboard.Data;

public sealed class DashboardDbContext(DbContextOptions<DashboardDbContext> options) : DbContext(options)
{
    public DbSet<CourseraRecord> CourseraRecords => Set<CourseraRecord>();

    public DbSet<GoogleFormsContact> GoogleFormsContacts => Set<GoogleFormsContact>();

    public DbSet<CognitoApplicant> CognitoApplicants => Set<CognitoApplicant>();

    public DbSet<DatasetState> DatasetStates => Set<DatasetState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CourseraRecord>(entity =>
        {
            entity.ToTable("CourseraRecords");
            entity.HasKey(record => record.Id);
            entity.Property(record => record.StudentName).IsRequired();
            entity.Property(record => record.CourseName).IsRequired();
            entity.HasIndex(record => new { record.StudentName, record.CourseName });
        });

        modelBuilder.Entity<GoogleFormsContact>(entity =>
        {
            entity.ToTable("GoogleFormsContacts");
            entity.HasKey(contact => contact.Id);
            entity.Property(contact => contact.MenteeName).IsRequired();
            entity.Property(contact => contact.MentorName).IsRequired();
            entity.Property(contact => contact.CommunicationMethod).IsRequired();
            entity.HasIndex(contact => new { contact.MenteeName, contact.MentorName });
            entity.HasIndex(contact => contact.CommunicationMethod);
        });

        modelBuilder.Entity<CognitoApplicant>(entity =>
        {
            entity.ToTable("CognitoApplicants");
            entity.HasKey(applicant => applicant.Id);
            entity.Property(applicant => applicant.ApplicantName).IsRequired();
            entity.HasIndex(applicant => applicant.County);
            entity.HasIndex(applicant => applicant.MajorOfChoice);
        });

        modelBuilder.Entity<DatasetState>(entity =>
        {
            entity.ToTable("DatasetStates");
            entity.HasKey(state => state.Source);
        });
    }
}
