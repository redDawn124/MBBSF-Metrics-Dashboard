using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MBBSFMetricsDashboard.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CognitoApplicants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ApplicantName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    SchoolLocation = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    County = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    MajorOfChoice = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CognitoApplicants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CourseraRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StudentName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CourseName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    HoursSpent = table.Column<double>(type: "REAL", nullable: false),
                    CompletionPercent = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseraRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DatasetStates",
                columns: table => new
                {
                    Source = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    IsSampleData = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastImportedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    LastFileName = table.Column<string>(type: "TEXT", maxLength: 260, nullable: true),
                    RowCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatasetStates", x => x.Source);
                });

            migrationBuilder.CreateTable(
                name: "GoogleFormsContacts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MenteeName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    MentorName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CommunicationMethod = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AdditionalNotes = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleFormsContacts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CognitoApplicants_County",
                table: "CognitoApplicants",
                column: "County");

            migrationBuilder.CreateIndex(
                name: "IX_CognitoApplicants_MajorOfChoice",
                table: "CognitoApplicants",
                column: "MajorOfChoice");

            migrationBuilder.CreateIndex(
                name: "IX_CourseraRecords_StudentName_CourseName",
                table: "CourseraRecords",
                columns: new[] { "StudentName", "CourseName" });

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormsContacts_CommunicationMethod",
                table: "GoogleFormsContacts",
                column: "CommunicationMethod");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormsContacts_MenteeName_MentorName",
                table: "GoogleFormsContacts",
                columns: new[] { "MenteeName", "MentorName" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CognitoApplicants");

            migrationBuilder.DropTable(
                name: "CourseraRecords");

            migrationBuilder.DropTable(
                name: "DatasetStates");

            migrationBuilder.DropTable(
                name: "GoogleFormsContacts");
        }
    }
}
