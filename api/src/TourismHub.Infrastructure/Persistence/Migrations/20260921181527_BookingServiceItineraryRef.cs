using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BookingServiceItineraryRef : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BookingItineraryId",
                schema: "operations",
                table: "booking_services",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_BookingItineraryId",
                schema: "operations",
                table: "booking_services",
                column: "BookingItineraryId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_booking_services_BookingItineraryId",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropColumn(
                name: "BookingItineraryId",
                schema: "operations",
                table: "booking_services"
            );
        }
    }
}
