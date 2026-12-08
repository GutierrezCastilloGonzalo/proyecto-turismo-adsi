using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameRateSupplementsToTourAddOns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "booking_items_rate_supplement_fkey",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropTable(name: "rate_supplements", schema: "pricing");

            migrationBuilder.DropCheckConstraint(
                name: "booking_items_line_xor_check",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.RenameColumn(
                name: "RateSupplementId",
                schema: "sales",
                table: "booking_items",
                newName: "TourAddOnId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_booking_items_RateSupplementId",
                schema: "sales",
                table: "booking_items",
                newName: "IX_booking_items_TourAddOnId"
            );

            migrationBuilder.CreateTable(
                name: "tour_add_ons",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    UnitPrice = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    metadata = table.Column<string>(type: "jsonb", nullable: true),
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
                    table.PrimaryKey("PK_tour_add_ons", x => x.Id);
                    table.CheckConstraint("tour_add_ons_amount_check", "\"UnitPrice\" >= 0");
                    table.ForeignKey(
                        name: "tour_add_ons_currency_fkey",
                        column: x => x.CurrencyId,
                        principalSchema: "catalog",
                        principalTable: "currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_add_ons_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_items_line_xor_check",
                schema: "sales",
                table: "booking_items",
                sql: "((\"TourVariantId\" IS NOT NULL)::int + (\"TourAddOnId\" IS NOT NULL)::int) = 1"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_add_ons_CurrencyId",
                schema: "pricing",
                table: "tour_add_ons",
                column: "CurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_add_ons_IsActive",
                schema: "pricing",
                table: "tour_add_ons",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_add_ons_TourId",
                schema: "pricing",
                table: "tour_add_ons",
                column: "TourId"
            );

            migrationBuilder.AddForeignKey(
                name: "booking_items_tour_add_on_fkey",
                schema: "sales",
                table: "booking_items",
                column: "TourAddOnId",
                principalSchema: "pricing",
                principalTable: "tour_add_ons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "booking_items_tour_add_on_fkey",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropTable(name: "tour_add_ons", schema: "pricing");

            migrationBuilder.DropCheckConstraint(
                name: "booking_items_line_xor_check",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.RenameColumn(
                name: "TourAddOnId",
                schema: "sales",
                table: "booking_items",
                newName: "RateSupplementId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_booking_items_TourAddOnId",
                schema: "sales",
                table: "booking_items",
                newName: "IX_booking_items_RateSupplementId"
            );

            migrationBuilder.CreateTable(
                name: "rate_supplements",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    DeletedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    ExtraAmount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    metadata = table.Column<string>(type: "jsonb", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    VariantType = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rate_supplements", x => x.Id);
                    table.CheckConstraint("rate_supplements_amount_check", "\"ExtraAmount\" >= 0");
                    table.ForeignKey(
                        name: "rate_supplements_currency_fkey",
                        column: x => x.CurrencyId,
                        principalSchema: "catalog",
                        principalTable: "currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "rate_supplements_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_items_line_xor_check",
                schema: "sales",
                table: "booking_items",
                sql: "((\"TourVariantId\" IS NOT NULL)::int + (\"RateSupplementId\" IS NOT NULL)::int) = 1"
            );

            migrationBuilder.CreateIndex(
                name: "IX_rate_supplements_CurrencyId",
                schema: "pricing",
                table: "rate_supplements",
                column: "CurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_rate_supplements_IsActive",
                schema: "pricing",
                table: "rate_supplements",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_rate_supplements_TourId",
                schema: "pricing",
                table: "rate_supplements",
                column: "TourId"
            );

            migrationBuilder.AddForeignKey(
                name: "booking_items_rate_supplement_fkey",
                schema: "sales",
                table: "booking_items",
                column: "RateSupplementId",
                principalSchema: "pricing",
                principalTable: "rate_supplements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }
    }
}
