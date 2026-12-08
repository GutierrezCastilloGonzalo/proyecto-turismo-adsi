using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRatesAndRateSupplementMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "metadata",
                schema: "pricing",
                table: "rate_supplements",
                type: "jsonb",
                nullable: true
            );

            migrationBuilder.CreateTable(
                name: "rates",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceModality = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    PassengerType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    NationalityType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    RoomType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    MinPax = table.Column<int>(type: "integer", nullable: false),
                    MaxPax = table.Column<int>(type: "integer", nullable: false),
                    Currency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false,
                        defaultValue: "USD"
                    ),
                    Amount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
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
                    table.PrimaryKey("PK_rates", x => x.Id);
                    table.CheckConstraint("rates_amount_check", "\"Amount\" >= 0");
                    table.CheckConstraint(
                        "rates_pax_check",
                        "\"MinPax\" > 0 AND \"MaxPax\" >= \"MinPax\""
                    );
                    table.ForeignKey(
                        name: "rates_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_rates_IsActive",
                schema: "pricing",
                table: "rates",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_rates_TourId",
                schema: "pricing",
                table: "rates",
                column: "TourId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_rates_TourId_ServiceModality_PassengerType",
                schema: "pricing",
                table: "rates",
                columns: new[] { "TourId", "ServiceModality", "PassengerType" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "rates", schema: "pricing");

            migrationBuilder.DropColumn(
                name: "metadata",
                schema: "pricing",
                table: "rate_supplements"
            );
        }
    }
}
