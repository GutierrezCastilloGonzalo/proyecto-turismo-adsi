using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChangePaymentReceiptToStoredFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ReceiptUrl", schema: "billing", table: "payments");

            migrationBuilder.AddColumn<string>(
                name: "Receipt",
                schema: "billing",
                table: "payments",
                type: "jsonb",
                nullable: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Receipt", schema: "billing", table: "payments");

            migrationBuilder.AddColumn<string>(
                name: "ReceiptUrl",
                schema: "billing",
                table: "payments",
                type: "text",
                nullable: true
            );
        }
    }
}
