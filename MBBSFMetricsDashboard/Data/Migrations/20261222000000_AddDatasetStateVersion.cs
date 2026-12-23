using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MBBSFMetricsDashboard.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatasetStateVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "DatasetStates",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "DatasetStates");
        }
    }
}
