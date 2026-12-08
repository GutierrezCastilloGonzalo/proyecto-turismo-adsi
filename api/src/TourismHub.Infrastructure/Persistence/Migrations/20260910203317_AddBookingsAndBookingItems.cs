using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingsAndBookingItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bookings",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LanguageId = table.Column<Guid>(type: "uuid", nullable: false),
                    TravelDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MainCurrency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false
                    ),
                    ExchangeRateUsed = table.Column<decimal>(
                        type: "numeric(12,6)",
                        precision: 12,
                        scale: 6,
                        nullable: true
                    ),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    TotalAmount = table.Column<decimal>(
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
                    table.PrimaryKey("PK_bookings", x => x.Id);
                    table.CheckConstraint(
                        "bookings_status_check",
                        "\"Status\" IN ('QUOTE', 'CONFIRMED', 'CANCELLED')"
                    );
                    table.ForeignKey(
                        name: "bookings_customer_fkey",
                        column: x => x.CustomerId,
                        principalSchema: "sales",
                        principalTable: "customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "bookings_language_fkey",
                        column: x => x.LanguageId,
                        principalSchema: "catalog",
                        principalTable: "languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "bookings_seller_fkey",
                        column: x => x.SellerId,
                        principalSchema: "sales",
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "bookings_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "booking_items",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    RateId = table.Column<Guid>(type: "uuid", nullable: true),
                    RateSupplementId = table.Column<Guid>(type: "uuid", nullable: true),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    OriginalAmount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    OriginalCurrency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false
                    ),
                    UnitAmount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    Subtotal = table.Column<decimal>(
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
                    table.PrimaryKey("PK_booking_items", x => x.Id);
                    table.CheckConstraint("booking_items_quantity_check", "\"Quantity\" > 0");
                    table.CheckConstraint(
                        "booking_items_rate_xor_check",
                        "((\"RateId\" IS NOT NULL)::int + (\"RateSupplementId\" IS NOT NULL)::int) = 1"
                    );
                    table.ForeignKey(
                        name: "booking_items_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "booking_items_rate_fkey",
                        column: x => x.RateId,
                        principalSchema: "pricing",
                        principalTable: "rates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "booking_items_rate_supplement_fkey",
                        column: x => x.RateSupplementId,
                        principalSchema: "pricing",
                        principalTable: "rate_supplements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_items_BookingId",
                schema: "sales",
                table: "booking_items",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_items_IsActive",
                schema: "sales",
                table: "booking_items",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_items_RateId",
                schema: "sales",
                table: "booking_items",
                column: "RateId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_booking_items_RateSupplementId",
                schema: "sales",
                table: "booking_items",
                column: "RateSupplementId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_Code",
                schema: "sales",
                table: "bookings",
                column: "Code",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_CustomerId",
                schema: "sales",
                table: "bookings",
                column: "CustomerId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_IsActive",
                schema: "sales",
                table: "bookings",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_LanguageId",
                schema: "sales",
                table: "bookings",
                column: "LanguageId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_SellerId",
                schema: "sales",
                table: "bookings",
                column: "SellerId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_Status",
                schema: "sales",
                table: "bookings",
                column: "Status"
            );

            migrationBuilder.CreateIndex(
                name: "IX_bookings_TourId",
                schema: "sales",
                table: "bookings",
                column: "TourId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "booking_items", schema: "sales");

            migrationBuilder.DropTable(name: "bookings", schema: "sales");
        }
    }
}
