using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuitarExtrasDeTour : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "booking_items_tour_add_on_fkey",
                schema: "sales",
                table: "booking_items"
            );

            // Las líneas de extra no sobreviven a la funcionalidad: se borran y cada reserva
            // afectada queda con el total de las líneas que le quedan, igual que hace el
            // handler de borrado de líneas.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    affected uuid[];
                BEGIN
                    SELECT array_agg(DISTINCT "BookingId")
                    INTO affected
                    FROM sales.booking_items
                    WHERE "TourAddOnId" IS NOT NULL;

                    DELETE FROM sales.booking_items
                    WHERE "TourAddOnId" IS NOT NULL;

                    UPDATE sales.bookings b
                    SET "TotalAmount" = COALESCE(
                            (
                                SELECT SUM(i."Subtotal")
                                FROM sales.booking_items i
                                WHERE i."BookingId" = b."Id"
                                  AND i."IsActive"
                                  AND i."DeletedAt" IS NULL
                            ),
                            0
                        ),
                        "UpdatedAt" = now()
                    WHERE b."Id" = ANY(affected);
                END $$;
                """
            );

            // i18n.entity_translations es polimórfica y auth.role_permissions se siembra desde el
            // catálogo en cada arranque; nada de esto cascadea al borrar la tabla o la columna.
            migrationBuilder.Sql(
                """DELETE FROM i18n.entity_translations WHERE "EntityType" = 'TourAddOn';"""
            );
            migrationBuilder.Sql(
                """DELETE FROM auth.role_permissions WHERE "Resource" = 'TourAddOn';"""
            );

            migrationBuilder.DropTable(name: "tour_add_ons", schema: "pricing");

            migrationBuilder.DropIndex(
                name: "IX_booking_items_TourAddOnId",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_items_line_xor_check",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropColumn(
                name: "TourAddOnId",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_items_tour_variant_check",
                schema: "sales",
                table: "booking_items",
                sql: "\"TourVariantId\" IS NOT NULL"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "booking_items_tour_variant_check",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.AddColumn<Guid>(
                name: "TourAddOnId",
                schema: "sales",
                table: "booking_items",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.CreateTable(
                name: "tour_add_ons",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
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
                    metadata = table.Column<string>(type: "jsonb", nullable: true),
                    UnitPrice = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    UpdatedAt = table.Column<DateTimeOffset>(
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

            migrationBuilder.CreateIndex(
                name: "IX_booking_items_TourAddOnId",
                schema: "sales",
                table: "booking_items",
                column: "TourAddOnId"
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
    }
}
