using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finale_Project.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SaleId",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    TotalRevenue = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sales", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_SaleId",
                table: "Transactions",
                column: "SaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Sales_SaleId",
                table: "Transactions",
                column: "SaleId",
                principalTable: "Sales",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Sales_SaleId",
                table: "Transactions");

            migrationBuilder.DropTable(
                name: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_SaleId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "SaleId",
                table: "Transactions");
        }
    }
}
