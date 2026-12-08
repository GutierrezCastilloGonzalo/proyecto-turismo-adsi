using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSuppliersItineraryCostsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "itinerary_costs",
                schema: "suppliers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItineraryId = table.Column<Guid>(type: "uuid", nullable: false),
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
                        nullable: false
                    ),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaxCapacity = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_itinerary_costs", x => x.Id);
                    table.CheckConstraint("itinerary_costs_amount_check", "\"CostAmount\" >= 0");
                    table.CheckConstraint(
                        "itinerary_costs_capacity_check",
                        "\"MaxCapacity\" IS NULL OR \"MaxCapacity\" > 0"
                    );
                    table.CheckConstraint(
                        "itinerary_costs_charge_type_check",
                        "\"ChargeType\" IN ('PER_PERSON', 'PER_GROUP', 'FREE')"
                    );
                    table.ForeignKey(
                        name: "itinerary_costs_currency_fkey",
                        column: x => x.CurrencyId,
                        principalSchema: "catalog",
                        principalTable: "currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "itinerary_costs_itinerary_fkey",
                        column: x => x.ItineraryId,
                        principalSchema: "catalog",
                        principalTable: "itineraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "itinerary_costs_service_fkey",
                        column: x => x.ServiceId,
                        principalSchema: "catalog",
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "itinerary_costs_supplier_fkey",
                        column: x => x.SupplierId,
                        principalSchema: "suppliers",
                        principalTable: "suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_itinerary_costs_CurrencyId",
                schema: "suppliers",
                table: "itinerary_costs",
                column: "CurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_itinerary_costs_IsActive",
                schema: "suppliers",
                table: "itinerary_costs",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_itinerary_costs_ItineraryId",
                schema: "suppliers",
                table: "itinerary_costs",
                column: "ItineraryId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_itinerary_costs_ServiceId",
                schema: "suppliers",
                table: "itinerary_costs",
                column: "ServiceId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_itinerary_costs_SupplierId",
                schema: "suppliers",
                table: "itinerary_costs",
                column: "SupplierId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "itinerary_costs", schema: "suppliers");
        }
    }
}
