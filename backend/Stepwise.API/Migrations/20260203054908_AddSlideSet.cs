using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stepwise.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSlideSet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_CollaborativeRooms_RoomId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_SessionId",
                table: "Questions");

            migrationBuilder.AddColumn<Guid>(
                name: "SlideSetId",
                table: "Sessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SlideSets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TotalSlides = table.Column<int>(type: "integer", nullable: false),
                    SlidesPath = table.Column<string>(type: "text", nullable: true),
                    SlideAspectRatio = table.Column<float>(type: "real", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SlideSets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SlideSetRegions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SlideSetId = table.Column<Guid>(type: "uuid", nullable: false),
                    SlideNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    X1 = table.Column<float>(type: "real", nullable: false),
                    Y1 = table.Column<float>(type: "real", nullable: false),
                    X2 = table.Column<float>(type: "real", nullable: false),
                    Y2 = table.Column<float>(type: "real", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SlideSetRegions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SlideSetRegions_SlideSets_SlideSetId",
                        column: x => x.SlideSetId,
                        principalTable: "SlideSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_SlideSetId",
                table: "Sessions",
                column: "SlideSetId");

            migrationBuilder.CreateIndex(
                name: "IX_SlideSetRegions_SlideSetId_SlideNumber",
                table: "SlideSetRegions",
                columns: new[] { "SlideSetId", "SlideNumber" });

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_CollaborativeRooms_RoomId",
                table: "Questions",
                column: "RoomId",
                principalTable: "CollaborativeRooms",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Sessions_SlideSets_SlideSetId",
                table: "Sessions",
                column: "SlideSetId",
                principalTable: "SlideSets",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_CollaborativeRooms_RoomId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_Sessions_SlideSets_SlideSetId",
                table: "Sessions");

            migrationBuilder.DropTable(
                name: "SlideSetRegions");

            migrationBuilder.DropTable(
                name: "SlideSets");

            migrationBuilder.DropIndex(
                name: "IX_Sessions_SlideSetId",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "SlideSetId",
                table: "Sessions");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_SessionId",
                table: "Questions",
                column: "SessionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_CollaborativeRooms_RoomId",
                table: "Questions",
                column: "RoomId",
                principalTable: "CollaborativeRooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
