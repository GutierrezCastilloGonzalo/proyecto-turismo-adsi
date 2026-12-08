using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddItineraryToTourImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ItineraryId",
                schema: "catalog",
                table: "tour_images",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_images_ItineraryId",
                schema: "catalog",
                table: "tour_images",
                column: "ItineraryId"
            );

            migrationBuilder.AddForeignKey(
                name: "tour_images_itinerary_fkey",
                schema: "catalog",
                table: "tour_images",
                column: "ItineraryId",
                principalSchema: "catalog",
                principalTable: "itineraries",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "tour_images_itinerary_fkey",
                schema: "catalog",
                table: "tour_images"
            );

            migrationBuilder.DropIndex(
                name: "IX_tour_images_ItineraryId",
                schema: "catalog",
                table: "tour_images"
            );

            migrationBuilder.DropColumn(
                name: "ItineraryId",
                schema: "catalog",
                table: "tour_images"
            );
        }
    }
}
