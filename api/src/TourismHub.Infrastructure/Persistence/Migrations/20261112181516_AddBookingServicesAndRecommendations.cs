using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingServicesAndRecommendations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "booking_recommendations",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecommendationId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecommendationText = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: false
                    ),
                    SortOrder = table.Column<int>(
                        type: "integer",
                        nullable: false,
                        defaultValue: 0
                    ),
                    IsEdited = table.Column<bool>(
                        type: "boolean",
                        nullable: false,
                        defaultValue: false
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
                    table.PrimaryKey("PK_booking_recommendations", x => x.Id);
                    table.CheckConstraint(
                        "booking_recommendations_sort_order_check",
                        "\"SortOrder\" >= 0"
                    );
                    table.ForeignKey(
                        name: "booking_recommendations_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "booking_recommendations_item_fkey",
                        column: x => x.BookingItemId,
                        principalSchema: "sales",
                        principalTable: "booking_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "booking_services",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ServiceName = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    IsIncluded = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
                        nullable: true
                    ),
                    SortOrder = table.Column<int>(
                        type: "integer",
                        nullable: false,
                        defaultValue: 0
                    ),
                    IsEdited = table.Column<bool>(
                        type: "boolean",
                        nullable: false,
                        defaultValue: false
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
                    table.PrimaryKey("PK_booking_services", x => x.Id);
                    table.CheckConstraint(
                        "booking_services_sort_order_check",
                        "\"SortOrder\" >= 0"
                    );
                    table.ForeignKey(
                        name: "booking_services_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "booking_services_item_fkey",
                        column: x => x.BookingItemId,
                        principalSchema: "sales",
                        principalTable: "booking_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_recommendations_BookingId",
                schema: "sales",
                table: "booking_recommendations",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_recommendations_BookingItemId",
                schema: "sales",
                table: "booking_recommendations",
                column: "BookingItemId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_recommendations_IsActive",
                schema: "sales",
                table: "booking_recommendations",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_BookingId",
                schema: "sales",
                table: "booking_services",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_BookingItemId",
                schema: "sales",
                table: "booking_services",
                column: "BookingItemId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_IsActive",
                schema: "sales",
                table: "booking_services",
                column: "IsActive"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "booking_recommendations", schema: "sales");

            migrationBuilder.DropTable(name: "booking_services", schema: "sales");
        }
    }
}
