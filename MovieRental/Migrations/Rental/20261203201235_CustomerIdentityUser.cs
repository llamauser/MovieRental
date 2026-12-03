using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieRental.Migrations.Rental
{
    /// <inheritdoc />
    public partial class CustomerIdentityUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdentityUserId",
                schema: "rental",
                table: "Customers",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "rental",
                table: "Customers",
                keyColumn: "Id",
                keyValue: 1,
                column: "IdentityUserId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "rental",
                table: "Customers",
                keyColumn: "Id",
                keyValue: 2,
                column: "IdentityUserId",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_IdentityUserId",
                schema: "rental",
                table: "Customers",
                column: "IdentityUserId",
                unique: true,
                filter: "[IdentityUserId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Customers_IdentityUserId",
                schema: "rental",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IdentityUserId",
                schema: "rental",
                table: "Customers");
        }
    }
}
