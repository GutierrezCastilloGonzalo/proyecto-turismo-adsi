using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIncidents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "incidents",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepartureId = table.Column<Guid>(type: "uuid", nullable: true),
                    PassengerId = table.Column<Guid>(type: "uuid", nullable: true),
                    IncidentType = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    Description = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: false
                    ),
                    IncidentDate = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    Status = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    ActionTaken = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: true
                    ),
                    IncidentCost = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: true
                    ),
                    Currency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false
                    ),
                    ResponsiblePerson = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: true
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
                    table.PrimaryKey("PK_incidents", x => x.Id);
                    table.CheckConstraint(
                        "incidents_cost_check",
                        "\"IncidentCost\" IS NULL OR \"IncidentCost\" >= 0"
                    );
                    table.CheckConstraint(
                        "incidents_status_check",
                        "\"Status\" IN ('OPEN', 'IN_PROGRESS', 'RESOLVED', 'CLOSED')"
                    );
                    table.ForeignKey(
                        name: "incidents_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "incidents_departure_fkey",
                        column: x => x.DepartureId,
                        principalSchema: "operations",
                        principalTable: "tour_departures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull
                    );
                    table.ForeignKey(
                        name: "incidents_passenger_fkey",
                        column: x => x.PassengerId,
                        principalSchema: "passengers",
                        principalTable: "passengers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_incidents_BookingId",
                schema: "operations",
                table: "incidents",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_incidents_DepartureId",
                schema: "operations",
                table: "incidents",
                column: "DepartureId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_incidents_IsActive",
                schema: "operations",
                table: "incidents",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_incidents_PassengerId",
                schema: "operations",
                table: "incidents",
                column: "PassengerId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_incidents_Status",
                schema: "operations",
                table: "incidents",
                column: "Status"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "incidents", schema: "operations");
        }
    }
}
