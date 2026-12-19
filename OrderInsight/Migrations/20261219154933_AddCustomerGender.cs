using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderInsight.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerGender : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomerGender",
                table: "Customers",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomerGender",
                table: "Customers");
        }
    }
}
