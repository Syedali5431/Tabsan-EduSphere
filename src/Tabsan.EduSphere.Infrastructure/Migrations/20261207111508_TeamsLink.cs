using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tabsan.EduSphere.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TeamsLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "teams_account_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MicrosoftUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MicrosoftEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LinkedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teams_account_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_teams_account_links_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "teams_channel_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseOfferingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeamId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ChannelId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ChannelName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LastSyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastTriedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teams_channel_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_teams_channel_links_course_offerings_CourseOfferingId",
                        column: x => x.CourseOfferingId,
                        principalTable: "course_offerings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "teams_chat_messages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseOfferingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LiveSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ChannelLinkId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ThreadId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ExternalMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReplyToId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SenderMicrosoftId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SenderName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SenderUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EditedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    AttachmentsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    IsHidden = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teams_chat_messages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_teams_chat_messages_course_offerings_CourseOfferingId",
                        column: x => x.CourseOfferingId,
                        principalTable: "course_offerings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "teams_meeting_imports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LiveSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrganizerId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    MeetingId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChatThreadId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AttendanceImportedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ChatImportedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Attendees = table.Column<int>(type: "int", nullable: false),
                    Matched = table.Column<int>(type: "int", nullable: false),
                    AttendeesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastTriedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teams_meeting_imports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_teams_meeting_imports_live_sessions_LiveSessionId",
                        column: x => x.LiveSessionId,
                        principalTable: "live_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "teams_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    DirectoryTenantId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ClientId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SecretEncrypted = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SaveMeetingChats = table.Column<bool>(type: "bit", nullable: false),
                    SyncChannels = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teams_settings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_teams_account_links_ms_email",
                table: "teams_account_links",
                columns: new[] { "TenantId", "MicrosoftEmail" });

            migrationBuilder.CreateIndex(
                name: "IX_teams_account_links_ms_user",
                table: "teams_account_links",
                columns: new[] { "TenantId", "MicrosoftUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_teams_account_links_user",
                table: "teams_account_links",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_teams_channel_links_offering_channel",
                table: "teams_channel_links",
                columns: new[] { "CourseOfferingId", "ChannelId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teams_chat_messages_channel",
                table: "teams_chat_messages",
                column: "ChannelLinkId");

            migrationBuilder.CreateIndex(
                name: "IX_teams_chat_messages_offering_reply",
                table: "teams_chat_messages",
                columns: new[] { "CourseOfferingId", "ReplyToId" });

            migrationBuilder.CreateIndex(
                name: "IX_teams_chat_messages_offering_sent",
                table: "teams_chat_messages",
                columns: new[] { "CourseOfferingId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_teams_chat_messages_session",
                table: "teams_chat_messages",
                column: "LiveSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_teams_chat_messages_thread_message",
                table: "teams_chat_messages",
                columns: new[] { "ThreadId", "ExternalMessageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teams_meeting_imports_session",
                table: "teams_meeting_imports",
                column: "LiveSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teams_settings_tenant",
                table: "teams_settings",
                column: "TenantId",
                unique: true,
                filter: "[TenantId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "teams_account_links");

            migrationBuilder.DropTable(
                name: "teams_channel_links");

            migrationBuilder.DropTable(
                name: "teams_chat_messages");

            migrationBuilder.DropTable(
                name: "teams_meeting_imports");

            migrationBuilder.DropTable(
                name: "teams_settings");
        }
    }
}
