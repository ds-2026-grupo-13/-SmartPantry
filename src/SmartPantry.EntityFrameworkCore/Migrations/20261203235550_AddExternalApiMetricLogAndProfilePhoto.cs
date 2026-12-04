using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPantry.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalApiMetricLogAndProfilePhoto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProfilePhotoUrl",
                table: "AbpUsers",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppExternalApiMetricLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    QueryType = table.Column<int>(type: "int", nullable: false),
                    DurationMs = table.Column<long>(type: "bigint", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    HttpStatusCode = table.Column<int>(type: "int", nullable: true),
                    ErrorCategory = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppExternalApiMetricLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppExternalApiMetricLogs_OccurredAtUtc",
                table: "AppExternalApiMetricLogs",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_AppExternalApiMetricLogs_Outcome",
                table: "AppExternalApiMetricLogs",
                column: "Outcome");

            migrationBuilder.CreateIndex(
                name: "IX_AppExternalApiMetricLogs_QueryType",
                table: "AppExternalApiMetricLogs",
                column: "QueryType");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppExternalApiMetricLogs");

            migrationBuilder.DropColumn(
                name: "ProfilePhotoUrl",
                table: "AbpUsers");
        }
    }
}
