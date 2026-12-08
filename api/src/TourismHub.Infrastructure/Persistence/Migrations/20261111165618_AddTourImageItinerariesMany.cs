using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourImageItinerariesMany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tour_image_itineraries",
                schema: "catalog",
                columns: table => new
                {
                    TourImageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItineraryId = table.Column<Guid>(type: "uuid", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_tour_image_itineraries",
                        x => new { x.TourImageId, x.ItineraryId }
                    );
                    table.ForeignKey(
                        name: "tour_image_itineraries_image_fkey",
                        column: x => x.TourImageId,
                        principalSchema: "catalog",
                        principalTable: "tour_images",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "tour_image_itineraries_itinerary_fkey",
                        column: x => x.ItineraryId,
                        principalSchema: "catalog",
                        principalTable: "itineraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_image_itineraries_ItineraryId",
                schema: "catalog",
                table: "tour_image_itineraries",
                column: "ItineraryId"
            );

            migrationBuilder.Sql(
                """
                INSERT INTO catalog.tour_image_itineraries ("TourImageId", "ItineraryId")
                SELECT "Id", "ItineraryId"
                FROM catalog.tour_images
                WHERE "ItineraryId" IS NOT NULL
                ON CONFLICT DO NOTHING;
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tour_image_itineraries", schema: "catalog");
        }
    }
}
