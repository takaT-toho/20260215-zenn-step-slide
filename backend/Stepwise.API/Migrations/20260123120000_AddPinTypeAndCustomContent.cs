using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stepwise.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPinTypeAndCustomContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add Type column to Pins table (default 0 = Question)
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Pins",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Add CustomContent column to Pins table (nullable)
            migrationBuilder.AddColumn<string>(
                name: "CustomContent",
                table: "Pins",
                type: "text",
                nullable: true);

            // Make RoomId nullable in Questions table
            migrationBuilder.AlterColumn<Guid>(
                name: "RoomId",
                table: "Questions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            // Drop and recreate the unique index on RoomId to allow nulls
            migrationBuilder.DropIndex(
                name: "IX_Questions_RoomId",
                table: "Questions");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_RoomId",
                table: "Questions",
                column: "RoomId",
                unique: true,
                filter: "\"RoomId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Type",
                table: "Pins");

            migrationBuilder.DropColumn(
                name: "CustomContent",
                table: "Pins");

            migrationBuilder.DropIndex(
                name: "IX_Questions_RoomId",
                table: "Questions");

            migrationBuilder.AlterColumn<Guid>(
                name: "RoomId",
                table: "Questions",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_RoomId",
                table: "Questions",
                column: "RoomId",
                unique: true);
        }
    }
}
