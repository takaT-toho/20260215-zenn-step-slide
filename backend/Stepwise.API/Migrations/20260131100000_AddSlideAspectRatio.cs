using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stepwise.API.Migrations;

public partial class AddSlideAspectRatio : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<float>(
            name: "SlideAspectRatio",
            table: "Sessions",
            type: "real",
            nullable: false,
            defaultValue: 1.7777778f); // 16/9
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "SlideAspectRatio",
            table: "Sessions");
    }
}
