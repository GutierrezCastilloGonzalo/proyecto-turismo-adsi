using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BookingPackages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Migración destructiva aprobada por negocio: las reservas existentes son de prueba
            // y no hay forma de deducir el tour de cada línea sin la cabecera. Se vacía todo lo
            // que cuelga de sales.bookings en orden de dependencias antes de tocar columnas
            // (booking_items.TourId nace NOT NULL con FK y no admite filas viejas).
            migrationBuilder.Sql(
                """
                DELETE FROM operations.incidents;
                DELETE FROM operations.booking_services;
                DELETE FROM passengers.passenger_documents;
                DELETE FROM passengers.passengers;
                DELETE FROM billing.payments;
                DELETE FROM billing.payment_holders;
                DELETE FROM sales.booking_item_values;
                DELETE FROM sales.booking_items;
                DELETE FROM sales.bookings;
                """
            );

            migrationBuilder.DropForeignKey(
                name: "bookings_tour_fkey",
                schema: "sales",
                table: "bookings"
            );

            migrationBuilder.DropIndex(
                name: "IX_bookings_TourId",
                schema: "sales",
                table: "bookings"
            );

            migrationBuilder.DropColumn(
                name: "ExchangeRateUsed",
                schema: "sales",
                table: "bookings"
            );

            migrationBuilder.DropColumn(name: "TourId", schema: "sales", table: "bookings");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "TravelDate",
                schema: "sales",
                table: "bookings",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date"
            );

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "sales",
                table: "bookings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<bool>(
                name: "NameIsCustom",
                schema: "sales",
                table: "bookings",
                type: "boolean",
                nullable: false,
                defaultValue: false
            );

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRateUsed",
                schema: "sales",
                table: "booking_items",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "RateDate",
                schema: "sales",
                table: "booking_items",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                schema: "sales",
                table: "booking_items",
                type: "integer",
                nullable: false,
                defaultValue: 0
            );

            migrationBuilder.AddColumn<Guid>(
                name: "TourId",
                schema: "sales",
                table: "booking_items",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000")
            );

            migrationBuilder.AddColumn<string>(
                name: "TourName",
                schema: "sales",
                table: "booking_items",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_items_BookingId_SortOrder",
                schema: "sales",
                table: "booking_items",
                columns: new[] { "BookingId", "SortOrder" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_items_TourId",
                schema: "sales",
                table: "booking_items",
                column: "TourId"
            );

            migrationBuilder.AddForeignKey(
                name: "booking_items_tour_fkey",
                schema: "sales",
                table: "booking_items",
                column: "TourId",
                principalSchema: "catalog",
                principalTable: "tours",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "booking_items_tour_fkey",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropIndex(
                name: "IX_booking_items_BookingId_SortOrder",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropIndex(
                name: "IX_booking_items_TourId",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropColumn(name: "Name", schema: "sales", table: "bookings");

            migrationBuilder.DropColumn(name: "NameIsCustom", schema: "sales", table: "bookings");

            migrationBuilder.DropColumn(
                name: "ExchangeRateUsed",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropColumn(name: "RateDate", schema: "sales", table: "booking_items");

            migrationBuilder.DropColumn(name: "SortOrder", schema: "sales", table: "booking_items");

            migrationBuilder.DropColumn(name: "TourId", schema: "sales", table: "booking_items");

            migrationBuilder.DropColumn(name: "TourName", schema: "sales", table: "booking_items");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "TravelDate",
                schema: "sales",
                table: "bookings",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1),
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true
            );

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRateUsed",
                schema: "sales",
                table: "bookings",
                type: "numeric(12,6)",
                precision: 12,
                scale: 6,
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "TourId",
                schema: "sales",
                table: "bookings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000")
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_TourId",
                schema: "sales",
                table: "bookings",
                column: "TourId"
            );

            migrationBuilder.AddForeignKey(
                name: "bookings_tour_fkey",
                schema: "sales",
                table: "bookings",
                column: "TourId",
                principalSchema: "catalog",
                principalTable: "tours",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }
    }
}
