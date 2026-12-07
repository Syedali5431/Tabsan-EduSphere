using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tabsan.EduSphere.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SchoolReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "report_phrases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_phrases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "report_rounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CampusId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InstitutionType = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    LevelFrom = table.Column<int>(type: "int", nullable: false),
                    LevelTo = table.Column<int>(type: "int", nullable: false),
                    PeriodFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodTo = table.Column<DateOnly>(type: "date", nullable: false),
                    DueAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResultTypes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ShowsAttendance = table.Column<bool>(type: "bit", nullable: false),
                    ShowsOutcomes = table.Column<bool>(type: "bit", nullable: false),
                    AsksRatings = table.Column<bool>(type: "bit", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_rounds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "report_class_teachers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoundId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    TeacherUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_class_teachers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_report_class_teachers_report_rounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "report_rounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "report_courses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoundId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseOfferingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    HandedInAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DecidedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_courses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_report_courses_report_rounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "report_rounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "student_reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoundId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GeneralComment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    GeneralByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Held = table.Column<bool>(type: "bit", nullable: false),
                    HeldReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ContentJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CorrectedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SeenAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_student_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_student_reports_report_rounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "report_rounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "subject_reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoundId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseOfferingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Effort = table.Column<byte>(type: "tinyint", nullable: true),
                    Behaviour = table.Column<byte>(type: "tinyint", nullable: true),
                    WrittenByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subject_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_subject_reports_report_rounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "report_rounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_report_class_teachers_class",
                table: "report_class_teachers",
                columns: new[] { "RoundId", "DepartmentId", "Level" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_report_courses_round_course",
                table: "report_courses",
                columns: new[] { "RoundId", "CourseOfferingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_report_phrases_owner",
                table: "report_phrases",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_report_rounds_tenant_period",
                table: "report_rounds",
                columns: new[] { "TenantId", "PeriodTo" });

            migrationBuilder.CreateIndex(
                name: "IX_student_reports_round_student",
                table: "student_reports",
                columns: new[] { "RoundId", "StudentProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_student_reports_student_published",
                table: "student_reports",
                columns: new[] { "StudentProfileId", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_subject_reports_round_course_student",
                table: "subject_reports",
                columns: new[] { "RoundId", "CourseOfferingId", "StudentProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subject_reports_student",
                table: "subject_reports",
                column: "StudentProfileId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "report_class_teachers");

            migrationBuilder.DropTable(
                name: "report_courses");

            migrationBuilder.DropTable(
                name: "report_phrases");

            migrationBuilder.DropTable(
                name: "student_reports");

            migrationBuilder.DropTable(
                name: "subject_reports");

            migrationBuilder.DropTable(
                name: "report_rounds");
        }
    }
}
