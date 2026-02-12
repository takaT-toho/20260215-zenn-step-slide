using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stepwise.API.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceCollaborativeRoomWithHighFive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop old tables (order matters due to FK constraints)
            migrationBuilder.DropTable(name: "QuestionEdits");
            migrationBuilder.DropTable(name: "RoomParticipants");

            // Drop FK from Questions to CollaborativeRooms (keep RoomId column for existing data)
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_CollaborativeRooms_RoomId",
                table: "Questions");

            // Drop unique index on Questions.RoomId
            migrationBuilder.DropIndex(
                name: "IX_Questions_RoomId",
                table: "Questions");

            // Re-create a non-unique index on Questions.RoomId (for existing data query)
            migrationBuilder.CreateIndex(
                name: "IX_Questions_RoomId",
                table: "Questions",
                column: "RoomId",
                unique: true,
                filter: "\"RoomId\" IS NOT NULL");

            // Drop FK from CollaborativeRooms to PinClusters
            migrationBuilder.DropTable(name: "CollaborativeRooms");

            // Create HighFiveRequests table
            migrationBuilder.CreateTable(
                name: "HighFiveRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClusterId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PairedWithUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PairedRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    PairedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HighFiveRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HighFiveRequests_PinClusters_ClusterId",
                        column: x => x.ClusterId,
                        principalTable: "PinClusters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HighFiveRequests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HighFiveRequests_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HighFiveRequests_ClusterId_Status",
                table: "HighFiveRequests",
                columns: new[] { "ClusterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HighFiveRequests_UserId_Status",
                table: "HighFiveRequests",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HighFiveRequests_SessionId",
                table: "HighFiveRequests",
                column: "SessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "HighFiveRequests");

            // Re-create CollaborativeRooms
            migrationBuilder.CreateTable(
                name: "CollaborativeRooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClusterId = table.Column<Guid>(type: "uuid", nullable: false),
                    DraftQuestion = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollaborativeRooms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CollaborativeRooms_PinClusters_ClusterId",
                        column: x => x.ClusterId,
                        principalTable: "PinClusters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CollaborativeRooms_ClusterId",
                table: "CollaborativeRooms",
                column: "ClusterId",
                unique: true);

            // Re-create RoomParticipants
            migrationBuilder.CreateTable(
                name: "RoomParticipants",
                columns: table => new
                {
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LeftAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    HasApproved = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomParticipants", x => new { x.RoomId, x.UserId });
                    table.ForeignKey(
                        name: "FK_RoomParticipants_CollaborativeRooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "CollaborativeRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Re-create QuestionEdits
            migrationBuilder.CreateTable(
                name: "QuestionEdits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionEdits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionEdits_CollaborativeRooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "CollaborativeRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Restore FK from Questions to CollaborativeRooms
            migrationBuilder.AddForeignKey(
                name: "FK_Questions_CollaborativeRooms_RoomId",
                table: "Questions",
                column: "RoomId",
                principalTable: "CollaborativeRooms",
                principalColumn: "Id");
        }
    }
}
