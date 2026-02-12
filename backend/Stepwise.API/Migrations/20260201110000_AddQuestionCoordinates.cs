using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stepwise.API.Migrations;

public partial class AddQuestionCoordinates : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<float>(
            name: "X",
            table: "Questions",
            type: "real",
            nullable: false,
            defaultValue: 50f);

        migrationBuilder.AddColumn<float>(
            name: "Y",
            table: "Questions",
            type: "real",
            nullable: false,
            defaultValue: 50f);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "X",
            table: "Questions");

        migrationBuilder.DropColumn(
            name: "Y",
            table: "Questions");
    }
}
