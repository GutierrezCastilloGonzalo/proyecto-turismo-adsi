using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPassengerDepartures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "passenger_departures",
                schema: "operations",
                columns: table => new
                {
                    DepartureId = table.Column<Guid>(type: "uuid", nullable: false),
                    PassengerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Attended = table.Column<bool>(type: "boolean", nullable: false),
                    OperationalNotes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "passenger_departures", schema: "operations");
        }
    }
}
