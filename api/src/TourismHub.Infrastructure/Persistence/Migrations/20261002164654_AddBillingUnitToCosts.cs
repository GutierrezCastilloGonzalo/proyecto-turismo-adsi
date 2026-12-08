using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBillingUnitToCosts : Migration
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
                name: "itinerary_costs_charge_type_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "itinerary_costs_free_amount_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_itinerary_costs_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_itinerary_costs_charge_type_check",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_itinerary_costs_free_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.RenameColumn(
                name: "CostAmount",
                schema: "suppliers",
                table: "itinerary_costs",
                newName: "UnitPrice"
            );

            migrationBuilder.RenameColumn(
                name: "ChargeType",
                schema: "suppliers",
                table: "itinerary_costs",
                newName: "BillingUnit"
            );

            migrationBuilder.RenameColumn(
                name: "CostAmount",
                schema: "sales",
                table: "booking_itinerary_costs",
                newName: "UnitPrice"
            );

            migrationBuilder.RenameColumn(
                name: "ChargeType",
                schema: "sales",
                table: "booking_itinerary_costs",
                newName: "BillingUnit"
            );

            // Backfill §5.1 del spec: PER_GROUP era un total cerrado → PER_LOT con cantidad 1.
            // PER_PERSON ya era precio unitario; FREE queda igual.
            migrationBuilder.Sql(
                """
                UPDATE "suppliers"."itinerary_costs" SET "BillingUnit" = 'PER_LOT' WHERE "BillingUnit" = 'PER_GROUP';
                UPDATE "sales"."booking_itinerary_costs" SET "BillingUnit" = 'PER_LOT' WHERE "BillingUnit" = 'PER_GROUP';
                """
            );

            migrationBuilder.AddColumn<decimal>(
                name: "Quantity",
                schema: "suppliers",
                table: "itinerary_costs",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 1m
            );

            migrationBuilder.AddColumn<decimal>(
                name: "Quantity",
                schema: "sales",
                table: "booking_itinerary_costs",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 1m
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_amount_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"UnitPrice\" IS NULL OR \"UnitPrice\" >= 0"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_billing_unit_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"BillingUnit\" IN ('PER_PERSON', 'PER_LOT', 'PER_ROOM_NIGHT', 'PER_NIGHT_FLAT', 'PER_VEHICLE_TRIP', 'FREE')"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_free_amount_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "(\"BillingUnit\" = 'FREE' AND \"UnitPrice\" IS NULL AND \"CurrencyId\" IS NULL) OR (\"BillingUnit\" != 'FREE' AND \"UnitPrice\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_quantity_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"Quantity\" > 0"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_itinerary_costs_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs",
                sql: "\"UnitPrice\" IS NULL OR \"UnitPrice\" >= 0"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_itinerary_costs_billing_unit_check",
                schema: "sales",
                table: "booking_itinerary_costs",
                sql: "\"BillingUnit\" IN ('PER_PERSON', 'PER_LOT', 'PER_ROOM_NIGHT', 'PER_NIGHT_FLAT', 'PER_VEHICLE_TRIP', 'FREE')"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_itinerary_costs_free_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs",
                sql: "(\"BillingUnit\" = 'FREE' AND \"UnitPrice\" IS NULL AND \"CurrencyId\" IS NULL) OR (\"BillingUnit\" != 'FREE' AND \"UnitPrice\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_itinerary_costs_quantity_check",
                schema: "sales",
                table: "booking_itinerary_costs",
                sql: "\"Quantity\" > 0"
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
                name: "itinerary_costs_billing_unit_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "itinerary_costs_free_amount_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "itinerary_costs_quantity_check",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_itinerary_costs_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_itinerary_costs_billing_unit_check",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_itinerary_costs_free_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.DropCheckConstraint(
                name: "booking_itinerary_costs_quantity_check",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.DropColumn(
                name: "Quantity",
                schema: "suppliers",
                table: "itinerary_costs"
            );

            migrationBuilder.DropColumn(
                name: "Quantity",
                schema: "sales",
                table: "booking_itinerary_costs"
            );

            migrationBuilder.RenameColumn(
                name: "UnitPrice",
                schema: "suppliers",
                table: "itinerary_costs",
                newName: "CostAmount"
            );

            migrationBuilder.RenameColumn(
                name: "BillingUnit",
                schema: "suppliers",
                table: "itinerary_costs",
                newName: "ChargeType"
            );

            migrationBuilder.RenameColumn(
                name: "UnitPrice",
                schema: "sales",
                table: "booking_itinerary_costs",
                newName: "CostAmount"
            );

            migrationBuilder.RenameColumn(
                name: "BillingUnit",
                schema: "sales",
                table: "booking_itinerary_costs",
                newName: "ChargeType"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_amount_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"CostAmount\" IS NULL OR \"CostAmount\" >= 0"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_charge_type_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "\"ChargeType\" IN ('PER_PERSON', 'PER_GROUP', 'FREE')"
            );

            migrationBuilder.AddCheckConstraint(
                name: "itinerary_costs_free_amount_check",
                schema: "suppliers",
                table: "itinerary_costs",
                sql: "(\"ChargeType\" = 'FREE' AND \"CostAmount\" IS NULL AND \"CurrencyId\" IS NULL) OR (\"ChargeType\" != 'FREE' AND \"CostAmount\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_itinerary_costs_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs",
                sql: "\"CostAmount\" IS NULL OR \"CostAmount\" >= 0"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_itinerary_costs_charge_type_check",
                schema: "sales",
                table: "booking_itinerary_costs",
                sql: "\"ChargeType\" IN ('PER_PERSON', 'PER_GROUP', 'FREE')"
            );

            migrationBuilder.AddCheckConstraint(
                name: "booking_itinerary_costs_free_amount_check",
                schema: "sales",
                table: "booking_itinerary_costs",
                sql: "(\"ChargeType\" = 'FREE' AND \"CostAmount\" IS NULL AND \"CurrencyId\" IS NULL) OR (\"ChargeType\" != 'FREE' AND \"CostAmount\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
            );
        }
    }
}
