using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceRatesWithTourVariantsOnBookingItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "booking_items_rate_fkey",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropTable(name: "rates", schema: "pricing");

            migrationBuilder.DropCheckConstraint(
                name: "booking_items_rate_xor_check",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.RenameColumn(
                name: "RateId",
                schema: "sales",
                table: "booking_items",
                newName: "TourVariantId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_booking_items_RateId",
                schema: "sales",
                table: "booking_items",
                newName: "IX_booking_items_TourVariantId"
            );

            migrationBuilder.AddColumn<string>(
                name: "VariantLabel",
                schema: "sales",
                table: "booking_items",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_items_line_xor_check",
                schema: "sales",
                table: "booking_items",
                sql: "((\"TourVariantId\" IS NOT NULL)::int + (\"RateSupplementId\" IS NOT NULL)::int) = 1"
            );

            migrationBuilder.AddForeignKey(
                name: "booking_items_tour_variant_fkey",
                schema: "sales",
                table: "booking_items",
                column: "TourVariantId",
                principalSchema: "pricing",
                principalTable: "tour_variants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "booking_items_tour_variant_fkey",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_items_line_xor_check",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropColumn(
                name: "VariantLabel",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.RenameColumn(
                name: "TourVariantId",
                schema: "sales",
                table: "booking_items",
                newName: "RateId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_booking_items_TourVariantId",
                schema: "sales",
                table: "booking_items",
                newName: "IX_booking_items_RateId"
            );

            migrationBuilder.CreateTable(
                name: "rates",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    DeletedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    MaxPax = table.Column<int>(type: "integer", nullable: false),
                    MinPax = table.Column<int>(type: "integer", nullable: false),
                    NationalityType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    PassengerType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    RoomType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    ServiceModality = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    UpdatedAt = table.Column<DateTimeOffset>(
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
                        name: "rates_currency_fkey",
                        column: x => x.CurrencyId,
                        principalSchema: "catalog",
                        principalTable: "currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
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

            migrationBuilder.AddCheckConstraint(
                name: "booking_items_rate_xor_check",
                schema: "sales",
                table: "booking_items",
                sql: "((\"RateId\" IS NOT NULL)::int + (\"RateSupplementId\" IS NOT NULL)::int) = 1"
            );

            migrationBuilder.CreateIndex(
                name: "IX_rates_CurrencyId",
                schema: "pricing",
                table: "rates",
                column: "CurrencyId"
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

            migrationBuilder.AddForeignKey(
                name: "booking_items_rate_fkey",
                schema: "sales",
                table: "booking_items",
                column: "RateId",
                principalSchema: "pricing",
                principalTable: "rates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }
    }
}
