using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finale_Project.Migrations
{
    public partial class AddUploadDateAndClickCountToBook : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ClickCount",
                table: "Books",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "UploadDate",
                table: "Books",
                type: "datetime2",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClickCount",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "UploadDate",
                table: "Books");
        }
    }
}
