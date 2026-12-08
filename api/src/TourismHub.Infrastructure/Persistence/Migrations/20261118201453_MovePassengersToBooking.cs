using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MovePassengersToBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "passengers_booking_item_fkey",
                schema: "passengers",
                table: "passengers"
            );

            migrationBuilder.RenameColumn(
                name: "BookingItemId",
                schema: "passengers",
                table: "passengers",
                newName: "BookingId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_passengers_BookingItemId",
                schema: "passengers",
                table: "passengers",
                newName: "IX_passengers_BookingId"
            );

            migrationBuilder.Sql(
                """
                UPDATE passengers.passengers p
                SET "BookingId" = bi."BookingId"
                FROM sales.booking_items bi
                WHERE p."BookingId" = bi."Id";
                """
            );

            migrationBuilder.AddForeignKey(
                name: "passengers_booking_fkey",
                schema: "passengers",
                table: "passengers",
                column: "BookingId",
                principalSchema: "sales",
                principalTable: "bookings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "passengers_booking_fkey",
                schema: "passengers",
                table: "passengers"
            );

            migrationBuilder.RenameColumn(
                name: "BookingId",
                schema: "passengers",
                table: "passengers",
                newName: "BookingItemId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_passengers_BookingId",
                schema: "passengers",
                table: "passengers",
                newName: "IX_passengers_BookingItemId"
            );

            migrationBuilder.Sql(
                """
                UPDATE passengers.passengers p
                SET "BookingItemId" = (
                    SELECT bi."Id"
                    FROM sales.booking_items bi
                    WHERE bi."BookingId" = p."BookingItemId"
                    ORDER BY bi."CreatedAt"
                    LIMIT 1
                );
                """
            );

            migrationBuilder.AddForeignKey(
                name: "passengers_booking_item_fkey",
                schema: "passengers",
                table: "passengers",
                column: "BookingItemId",
                principalSchema: "sales",
                principalTable: "booking_items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade
            );
        }
    }
}
