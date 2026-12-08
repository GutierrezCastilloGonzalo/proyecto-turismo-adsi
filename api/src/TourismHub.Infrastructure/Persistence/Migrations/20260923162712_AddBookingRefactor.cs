using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingRefactor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PaxCount",
                schema: "sales",
                table: "bookings",
                type: "integer",
                nullable: false,
                defaultValue: 0
            );

            // Backfill: el PAX de ventas existentes es el máximo de sus líneas (1 si no tienen).
            migrationBuilder.Sql(
                """
                UPDATE "sales"."bookings" b SET "PaxCount" = COALESCE(
                    (SELECT MAX("Quantity") FROM "sales"."booking_items" i
                     WHERE i."BookingId" = b."Id" AND i."IsActive"),
                    1)
                """
            );

            migrationBuilder.AddColumn<string>(
                name: "CustomizationNotes",
                schema: "sales",
                table: "booking_items",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "IsCustomized",
                schema: "sales",
                table: "booking_items",
                type: "boolean",
                nullable: false,
                defaultValue: false
            );

            migrationBuilder.CreateTable(
                name: "reversal_reasons",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(
                        type: "character varying(120)",
                        maxLength: 120,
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
                    table.PrimaryKey("PK_reversal_reasons", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "booking_status_transitions",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    ToStatus = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    ReasonId = table.Column<Guid>(type: "uuid", nullable: true),
                    Detail = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
                        nullable: true
                    ),
                    CreatedByAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotJson = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_booking_status_transitions", x => x.Id);
                    table.ForeignKey(
                        name: "booking_status_transitions_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "booking_status_transitions_reason_fkey",
                        column: x => x.ReasonId,
                        principalSchema: "sales",
                        principalTable: "reversal_reasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.AddCheckConstraint(
                name: "bookings_pax_count_check",
                schema: "sales",
                table: "bookings",
                sql: "\"PaxCount\" > 0"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_status_transitions_BookingId",
                schema: "sales",
                table: "booking_status_transitions",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_status_transitions_IsActive",
                schema: "sales",
                table: "booking_status_transitions",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_status_transitions_ReasonId",
                schema: "sales",
                table: "booking_status_transitions",
                column: "ReasonId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_reversal_reasons_IsActive",
                schema: "sales",
                table: "reversal_reasons",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_reversal_reasons_Name",
                schema: "sales",
                table: "reversal_reasons",
                column: "Name",
                unique: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "booking_status_transitions", schema: "sales");

            migrationBuilder.DropTable(name: "reversal_reasons", schema: "sales");

            migrationBuilder.DropCheckConstraint(
                name: "bookings_pax_count_check",
                schema: "sales",
                table: "bookings"
            );

            migrationBuilder.DropColumn(name: "PaxCount", schema: "sales", table: "bookings");

            migrationBuilder.DropColumn(
                name: "CustomizationNotes",
                schema: "sales",
                table: "booking_items"
            );

            migrationBuilder.DropColumn(
                name: "IsCustomized",
                schema: "sales",
                table: "booking_items"
            );
        }
    }
}
