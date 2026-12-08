using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOperationsTourDeparturesSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "operations");

            migrationBuilder.CreateTable(
                name: "tour_departures",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepartureDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    GuideId = table.Column<Guid>(type: "uuid", nullable: true),
                    TransportId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaxCapacity = table.Column<int>(type: "integer", nullable: true),
                    Language = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tour_departures", schema: "operations");
        }
    }
}
