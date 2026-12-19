using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderInsight.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderDateStatusIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_OrderDate",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderDate_OrderStatus",
                table: "Orders",
                columns: new[] { "OrderDate", "OrderStatus" })
                .Annotation("SqlServer:Include", new[] { "CustomerId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_OrderDate_OrderStatus",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderDate",
                table: "Orders",
                column: "OrderDate");
        }
    }
}
