using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyItineraryCostsForFreeChargeType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "itinerary_costs_amount_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "itinerary_costs_capacity_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropColumn(
                name: "MaxCapacity",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.AlterColumn<Guid>(
                name: "CurrencyId",
                schema: "suppliers",
                table: "itinerary_costs",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid"
            );

            migrationBuilder.AlterColumn<decimal>(
                name: "CostAmount",
                schema: "suppliers",
                table: "itinerary_costs",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2
            );

            // Con el esquema viejo todo FREE tenía monto 0 y moneda (ambas NOT NULL); sin este
            // backfill el check de abajo rechaza esas filas y la migración queda a medias.
            migrationBuilder.Sql(
                """
                UPDATE suppliers.itinerary_costs
                SET "CostAmount" = NULL, "CurrencyId" = NULL
                WHERE "ChargeType" = 'FREE';
                """
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_amount_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"CostAmount\" IS NULL OR \"CostAmount\" >= 0"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_free_amount_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "(\"ChargeType\" = 'FREE' AND \"CostAmount\" IS NULL AND \"CurrencyId\" IS NULL) OR (\"ChargeType\" != 'FREE' AND \"CostAmount\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "itinerary_costs_amount_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "itinerary_costs_free_amount_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.AlterColumn<Guid>(
                name: "CurrencyId",
                schema: "suppliers",
                table: "itinerary_costs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true
            );

            migrationBuilder.AlterColumn<decimal>(
                name: "CostAmount",
                schema: "suppliers",
                table: "itinerary_costs",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2,
                oldNullable: true
            );

            migrationBuilder.AddColumn<int>(
                name: "MaxCapacity",
                schema: "suppliers",
                table: "itinerary_costs",
                type: "integer",
                nullable: true
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_amount_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"CostAmount\" >= 0"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_capacity_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"MaxCapacity\" IS NULL OR \"MaxCapacity\" > 0"
            );
        }
    }
}
