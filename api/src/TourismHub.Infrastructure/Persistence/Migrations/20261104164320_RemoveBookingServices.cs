using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveBookingServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "booking_services_booking_fkey",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropForeignKey(
                name: "booking_services_itinerary_fkey",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropForeignKey(
                name: "booking_services_service_fkey",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropForeignKey(
                name: "booking_services_supplier_fkey",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropForeignKey(
                name: "booking_services_passenger_fkey",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropIndex(
                name: "IX_booking_services_DepartureId",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropTable(name: "booking_services", schema: "operations");

            migrationBuilder.Sql(
                "DELETE FROM auth.role_permissions WHERE \"Resource\" = 'BookingService';"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "booking_services",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItineraryId = table.Column<Guid>(type: "uuid", nullable: true),
                    PassengerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActualCost = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: true
                    ),
                    BookingItineraryId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConfirmationCode = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    Currency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false
                    ),
                    DeletedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    DepartureId = table.Column<Guid>(type: "uuid", nullable: true),
                    EstimatedCost = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: true
                    ),
                    PurchaseDeadline = table.Column<DateOnly>(type: "date", nullable: true),
                    ServiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    UpdatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_services", x => x.Id);
                    table.CheckConstraint(
                        "booking_services_actual_cost_check",
                        "\"ActualCost\" IS NULL OR \"ActualCost\" >= 0"
                    );
                    table.CheckConstraint(
                        "booking_services_estimated_cost_check",
                        "\"EstimatedCost\" >= 0"
                    );
                    table.CheckConstraint(
                        "booking_services_status_check",
                        "\"Status\" IN ('TO_REQUEST', 'REQUESTED', 'BLOCKED', 'PURCHASED', 'CONFIRMED', 'RECONFIRMED', 'DELIVERED', 'USED', 'NOT_AVAILABLE', 'CANCELLED')"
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
                        name: "booking_services_itinerary_fkey",
                        column: x => x.ItineraryId,
                        principalSchema: "catalog",
                        principalTable: "itineraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull
                    );
                    table.ForeignKey(
                        name: "booking_services_passenger_fkey",
                        column: x => x.PassengerId,
                        principalSchema: "passengers",
                        principalTable: "passengers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "booking_services_service_fkey",
                        column: x => x.ServiceId,
                        principalSchema: "catalog",
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "booking_services_supplier_fkey",
                        column: x => x.SupplierId,
                        principalSchema: "suppliers",
                        principalTable: "suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_BookingId",
                schema: "operations",
                table: "booking_services",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_BookingItineraryId",
                schema: "operations",
                table: "booking_services",
                column: "BookingItineraryId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_DepartureId",
                schema: "operations",
                table: "booking_services",
                column: "DepartureId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_IsActive",
                schema: "operations",
                table: "booking_services",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_ItineraryId",
                schema: "operations",
                table: "booking_services",
                column: "ItineraryId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_PassengerId",
                schema: "operations",
                table: "booking_services",
                column: "PassengerId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_ServiceId",
                schema: "operations",
                table: "booking_services",
                column: "ServiceId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_Status",
                schema: "operations",
                table: "booking_services",
                column: "Status"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_services_SupplierId",
                schema: "operations",
                table: "booking_services",
                column: "SupplierId"
            );
        }
    }
}
