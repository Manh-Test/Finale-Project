using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finale_Project.Migrations
{
    /// <inheritdoc />
    public partial class AddOnSaleToBook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OnSale",
                table: "Books",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "SalePrice",
                table: "Books",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OnSale",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "SalePrice",
                table: "Books");
        }
    }
}
