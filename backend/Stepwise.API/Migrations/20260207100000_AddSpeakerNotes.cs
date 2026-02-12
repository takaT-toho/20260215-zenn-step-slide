using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stepwise.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSpeakerNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SpeakerNotes",
                table: "SlideSets",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SpeakerNotes",
                table: "SlideSets");
        }
    }
}
