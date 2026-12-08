using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingItemOptionalValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "booking_item_values",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourAttributeValueId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantAttributeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValueLabel = table.Column<string>(
                        type: "character varying(150)",
                        maxLength: 150,
                        nullable: false
                    ),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    UpdatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    DeletedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_item_values", x => x.Id);
                    table.ForeignKey(
                        name: "booking_item_values_item_fkey",
                        column: x => x.BookingItemId,
                        principalSchema: "sales",
                        principalTable: "booking_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "booking_item_values_value_fkey",
                        column: x => x.TourAttributeValueId,
                        principalSchema: "pricing",
                        principalTable: "tour_attribute_values",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_item_values_BookingItemId_VariantAttributeId",
                schema: "sales",
                table: "booking_item_values",
                columns: new[] { "BookingItemId", "VariantAttributeId" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_item_values_IsActive",
                schema: "sales",
                table: "booking_item_values",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_item_values_TourAttributeValueId",
                schema: "sales",
                table: "booking_item_values",
                column: "TourAttributeValueId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "booking_item_values", schema: "sales");
        }
    }
}
