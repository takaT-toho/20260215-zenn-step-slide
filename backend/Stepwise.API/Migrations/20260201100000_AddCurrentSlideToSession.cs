using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stepwise.API.Migrations;

public partial class AddCurrentSlideToSession : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CurrentSlide",
            table: "Sessions",
            type: "integer",
            nullable: false,
            defaultValue: 1);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "CurrentSlide",
            table: "Sessions");
    }
}
