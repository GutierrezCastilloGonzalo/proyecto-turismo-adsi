using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BookingItineraries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "booking_itineraries",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    DayNumber = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: false
                    ),
                    Description = table.Column<string>(
                        type: "character varying(10000)",
                        maxLength: 10000,
                        nullable: true
                    ),
                    SourceItineraryId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_booking_itineraries", x => x.Id);
                    table.CheckConstraint("booking_itineraries_day_check", "\"DayNumber\" > 0");
                    table.ForeignKey(
                        name: "booking_itineraries_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "booking_itineraries_item_fkey",
                        column: x => x.BookingItemId,
                        principalSchema: "sales",
                        principalTable: "booking_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "booking_itinerary_costs",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingItineraryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChargeType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    CostAmount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: true
                    ),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceItineraryCostId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_booking_itinerary_costs", x => x.Id);
                    table.CheckConstraint(
                        "booking_itinerary_costs_amount_check",
                        "\"CostAmount\" IS NULL OR \"CostAmount\" >= 0"
                    );
                    table.CheckConstraint(
                        "booking_itinerary_costs_charge_type_check",
                        "\"ChargeType\" IN ('PER_PERSON', 'PER_GROUP', 'FREE')"
                    );
                    table.CheckConstraint(
                        "booking_itinerary_costs_free_amount_check",
                        "(\"ChargeType\" = 'FREE' AND \"CostAmount\" IS NULL AND \"CurrencyId\" IS NULL) OR (\"ChargeType\" != 'FREE' AND \"CostAmount\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
                    );
                    table.ForeignKey(
                        name: "booking_itinerary_costs_currency_fkey",
                        column: x => x.CurrencyId,
                        principalSchema: "catalog",
                        principalTable: "currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "booking_itinerary_costs_itinerary_fkey",
                        column: x => x.BookingItineraryId,
                        principalSchema: "sales",
                        principalTable: "booking_itineraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "booking_itinerary_costs_service_fkey",
                        column: x => x.ServiceId,
                        principalSchema: "catalog",
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "booking_itinerary_costs_supplier_fkey",
                        column: x => x.SupplierId,
                        principalSchema: "suppliers",
                        principalTable: "suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itineraries_BookingId_DayNumber",
                schema: "sales",
                table: "booking_itineraries",
                columns: new[] { "BookingId", "DayNumber" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itineraries_BookingItemId",
                schema: "sales",
                table: "booking_itineraries",
                column: "BookingItemId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itineraries_IsActive",
                schema: "sales",
                table: "booking_itineraries",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itinerary_costs_BookingItineraryId",
                schema: "sales",
                table: "booking_itinerary_costs",
                column: "BookingItineraryId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itinerary_costs_CurrencyId",
                schema: "sales",
                table: "booking_itinerary_costs",
                column: "CurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itinerary_costs_IsActive",
                schema: "sales",
                table: "booking_itinerary_costs",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itinerary_costs_ServiceId",
                schema: "sales",
                table: "booking_itinerary_costs",
                column: "ServiceId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_itinerary_costs_SupplierId",
                schema: "sales",
                table: "booking_itinerary_costs",
                column: "SupplierId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "booking_itinerary_costs", schema: "sales");

            migrationBuilder.DropTable(name: "booking_itineraries", schema: "sales");
        }
    }
}
