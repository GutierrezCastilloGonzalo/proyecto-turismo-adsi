using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveTourDepartures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE operations.booking_services SET \"DepartureId\" = NULL WHERE \"DepartureId\" IS NOT NULL;"
            );
            migrationBuilder.Sql(
                "UPDATE operations.incidents SET \"DepartureId\" = NULL WHERE \"DepartureId\" IS NOT NULL;"
            );

            migrationBuilder.DropForeignKey(
                name: "booking_services_departure_fkey",
                schema: "operations",
                table: "booking_services"
            );

            migrationBuilder.DropForeignKey(
                name: "incidents_departure_fkey",
                schema: "operations",
                table: "incidents"
            );

            migrationBuilder.DropTable(name: "passenger_departures", schema: "operations");

            migrationBuilder.DropTable(name: "tour_departures", schema: "operations");

            migrationBuilder.Sql(
                "DELETE FROM auth.role_permissions WHERE \"Resource\" = 'TourDeparture';"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tour_departures",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GuideId = table.Column<Guid>(type: "uuid", nullable: true),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransportId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    DeletedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    DepartureDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Language = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    MaxCapacity = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_tour_departures", x => x.Id);
                    table.CheckConstraint(
                        "tour_departures_capacity_check",
                        "\"MaxCapacity\" IS NULL OR \"MaxCapacity\" > 0"
                    );
                    table.CheckConstraint(
                        "tour_departures_status_check",
                        "\"Status\" IN ('PENDING', 'IN_PROGRESS', 'FINISHED', 'CANCELLED')"
                    );
                    table.ForeignKey(
                        name: "tour_departures_guide_fkey",
                        column: x => x.GuideId,
                        principalSchema: "suppliers",
                        principalTable: "suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_departures_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_departures_transport_fkey",
                        column: x => x.TransportId,
                        principalSchema: "suppliers",
                        principalTable: "suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "passenger_departures",
                schema: "operations",
                columns: table => new
                {
                    DepartureId = table.Column<Guid>(type: "uuid", nullable: false),
                    PassengerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Attended = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    OperationalNotes = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_passenger_departures",
                        x => new { x.DepartureId, x.PassengerId }
                    );
                    table.CheckConstraint(
                        "passenger_departures_notes_check",
                        "\"OperationalNotes\" IS NULL OR length(\"OperationalNotes\") <= 500"
                    );
                    table.ForeignKey(
                        name: "passenger_departures_departure_fkey",
                        column: x => x.DepartureId,
                        principalSchema: "operations",
                        principalTable: "tour_departures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "passenger_departures_passenger_fkey",
                        column: x => x.PassengerId,
                        principalSchema: "passengers",
                        principalTable: "passengers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_passenger_departures_PassengerId",
                schema: "operations",
                table: "passenger_departures",
                column: "PassengerId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_departures_DepartureDate",
                schema: "operations",
                table: "tour_departures",
                column: "DepartureDate"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_departures_GuideId",
                schema: "operations",
                table: "tour_departures",
                column: "GuideId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_departures_IsActive",
                schema: "operations",
                table: "tour_departures",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_departures_Status",
                schema: "operations",
                table: "tour_departures",
                column: "Status"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_departures_TransportId",
                schema: "operations",
                table: "tour_departures",
                column: "TransportId"
            );

            migrationBuilder.CreateIndex(
                name: "tour_departures_tour_date_unique",
                schema: "operations",
                table: "tour_departures",
                columns: new[] { "TourId", "DepartureDate" },
                unique: true
            );

            migrationBuilder.AddForeignKey(
                name: "booking_services_departure_fkey",
                schema: "operations",
                table: "booking_services",
                column: "DepartureId",
                principalSchema: "operations",
                principalTable: "tour_departures",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull
            );

            migrationBuilder.AddForeignKey(
                name: "incidents_departure_fkey",
                schema: "operations",
                table: "incidents",
                column: "DepartureId",
                principalSchema: "operations",
                principalTable: "tour_departures",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull
            );
        }
    }
}
