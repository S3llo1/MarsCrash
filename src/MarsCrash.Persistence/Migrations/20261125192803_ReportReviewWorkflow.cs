using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarsCrash.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReportReviewWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReturnReason",
                table: "CrashReports",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReturnedAtUtc",
                table: "CrashReports",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReviewRound",
                table: "CrashReports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "SubmittedByCitizen",
                table: "CrashReports",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmittedByUserId",
                table: "CrashReports",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "VerifiedAtUtc",
                table: "CrashReports",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VerifiedByUserId",
                table: "CrashReports",
                type: "uniqueidentifier",
                nullable: true);

            // Reports submitted before the review step: submitter = creator, round 1, citizen = creator holds no official role.
            migrationBuilder.Sql("""
                UPDATE r SET
                    r.SubmittedByUserId = r.CreatedByUserId,
                    r.ReviewRound = 1,
                    r.SubmittedByCitizen = CASE WHEN EXISTS (
                        SELECT 1 FROM AspNetUserRoles ur JOIN AspNetRoles ro ON ro.Id = ur.RoleId
                        WHERE ur.UserId = r.CreatedByUserId AND ro.Name IN (N'Officer', N'DistrictAdmin', N'NationalAdmin')
                    ) THEN 0 ELSE 1 END
                FROM CrashReports r
                WHERE r.Status = 2 AND r.SubmittedByUserId IS NULL;
                """);

            migrationBuilder.CreateTable(
                name: "ReviewNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Round = table.Column<int>(type: "int", nullable: false),
                    Section = table.Column<byte>(type: "tinyint", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ReviewerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReviewNotes_AspNetUsers_ReviewerUserId",
                        column: x => x.ReviewerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ReviewNotes_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_Status_SubmittedByUserId",
                table: "CrashReports",
                columns: new[] { "Status", "SubmittedByUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_SubmittedByUserId",
                table: "CrashReports",
                column: "SubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewNotes_CrashReportId_Round",
                table: "ReviewNotes",
                columns: new[] { "CrashReportId", "Round" });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewNotes_ReviewerUserId",
                table: "ReviewNotes",
                column: "ReviewerUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CrashReports_AspNetUsers_SubmittedByUserId",
                table: "CrashReports",
                column: "SubmittedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrashReports_AspNetUsers_SubmittedByUserId",
                table: "CrashReports");

            migrationBuilder.DropTable(
                name: "ReviewNotes");

            migrationBuilder.DropIndex(
                name: "IX_CrashReports_Status_SubmittedByUserId",
                table: "CrashReports");

            migrationBuilder.DropIndex(
                name: "IX_CrashReports_SubmittedByUserId",
                table: "CrashReports");

            migrationBuilder.DropColumn(
                name: "ReturnReason",
                table: "CrashReports");

            migrationBuilder.DropColumn(
                name: "ReturnedAtUtc",
                table: "CrashReports");

            migrationBuilder.DropColumn(
                name: "ReviewRound",
                table: "CrashReports");

            migrationBuilder.DropColumn(
                name: "SubmittedByCitizen",
                table: "CrashReports");

            migrationBuilder.DropColumn(
                name: "SubmittedByUserId",
                table: "CrashReports");

            migrationBuilder.DropColumn(
                name: "VerifiedAtUtc",
                table: "CrashReports");

            migrationBuilder.DropColumn(
                name: "VerifiedByUserId",
                table: "CrashReports");
        }
    }
}
