using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchasesSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "purchases");

            migrationBuilder.CreateTable(
                name: "purchase_orders",
                schema: "purchases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    ConfirmationCode = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    Notes = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: true
                    ),
                    PaymentDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    TotalAmount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    SentAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    ConfirmedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    CancelledAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    CancellationReason = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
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
                    table.PrimaryKey("PK_purchase_orders", x => x.Id);
                    table.CheckConstraint(
                        "purchase_orders_status_check",
                        "\"Status\" IN ('DRAFT', 'SENT', 'CONFIRMED', 'CANCELLED')"
                    );
                    table.CheckConstraint("purchase_orders_total_check", "\"TotalAmount\" >= 0");
                    table.ForeignKey(
                        name: "purchase_orders_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "purchase_orders_currency_fkey",
                        column: x => x.CurrencyId,
                        principalSchema: "catalog",
                        principalTable: "currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "purchase_orders_supplier_fkey",
                        column: x => x.SupplierId,
                        principalSchema: "suppliers",
                        principalTable: "suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "purchase_order_lines",
                schema: "purchases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingItineraryCostId = table.Column<Guid>(type: "uuid", nullable: true),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceName = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: false
                    ),
                    DayNumber = table.Column<int>(type: "integer", nullable: false),
                    ServiceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BillingUnit = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    Quantity = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    UnitPrice = table.Column<decimal>(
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
                    table.PrimaryKey("PK_purchase_order_lines", x => x.Id);
                    table.CheckConstraint(
                        "purchase_order_lines_billing_unit_check",
                        "\"BillingUnit\" IN ('PER_PERSON', 'PER_LOT', 'PER_ROOM_NIGHT', 'PER_NIGHT_FLAT', 'PER_VEHICLE_TRIP')"
                    );
                    table.CheckConstraint("purchase_order_lines_day_check", "\"DayNumber\" > 0");
                    table.CheckConstraint(
                        "purchase_order_lines_quantity_check",
                        "\"Quantity\" > 0"
                    );
                    table.CheckConstraint(
                        "purchase_order_lines_unit_price_check",
                        "\"UnitPrice\" >= 0"
                    );
                    table.ForeignKey(
                        name: "purchase_order_lines_cost_fkey",
                        column: x => x.BookingItineraryCostId,
                        principalSchema: "sales",
                        principalTable: "booking_itinerary_costs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "purchase_order_lines_order_fkey",
                        column: x => x.PurchaseOrderId,
                        principalSchema: "purchases",
                        principalTable: "purchase_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "purchase_order_lines_service_fkey",
                        column: x => x.ServiceId,
                        principalSchema: "catalog",
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "supplier_payments",
                schema: "purchases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    PaymentDate = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    Method = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    Reference = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: true
                    ),
                    Receipt = table.Column<string>(type: "jsonb", nullable: true),
                    VoidReason = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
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
                    table.PrimaryKey("PK_supplier_payments", x => x.Id);
                    table.CheckConstraint("supplier_payments_amount_check", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "supplier_payments_order_fkey",
                        column: x => x.PurchaseOrderId,
                        principalSchema: "purchases",
                        principalTable: "purchase_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_lines_IsActive",
                schema: "purchases",
                table: "purchase_order_lines",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_lines_PurchaseOrderId",
                schema: "purchases",
                table: "purchase_order_lines",
                column: "PurchaseOrderId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_lines_ServiceId",
                schema: "purchases",
                table: "purchase_order_lines",
                column: "ServiceId"
            );

            migrationBuilder.CreateIndex(
                name: "purchase_order_lines_cost_live_uidx",
                schema: "purchases",
                table: "purchase_order_lines",
                column: "BookingItineraryCostId",
                unique: true,
                filter: "\"BookingItineraryCostId\" IS NOT NULL"
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_BookingId",
                schema: "purchases",
                table: "purchase_orders",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_Code",
                schema: "purchases",
                table: "purchase_orders",
                column: "Code",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_CurrencyId",
                schema: "purchases",
                table: "purchase_orders",
                column: "CurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_IsActive",
                schema: "purchases",
                table: "purchase_orders",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_Status",
                schema: "purchases",
                table: "purchase_orders",
                column: "Status"
            );

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_SupplierId",
                schema: "purchases",
                table: "purchase_orders",
                column: "SupplierId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_supplier_payments_IsActive",
                schema: "purchases",
                table: "supplier_payments",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_supplier_payments_PaymentDate",
                schema: "purchases",
                table: "supplier_payments",
                column: "PaymentDate"
            );

            migrationBuilder.CreateIndex(
                name: "IX_supplier_payments_PurchaseOrderId",
                schema: "purchases",
                table: "supplier_payments",
                column: "PurchaseOrderId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "purchase_order_lines", schema: "purchases");

            migrationBuilder.DropTable(name: "supplier_payments", schema: "purchases");

            migrationBuilder.DropTable(name: "purchase_orders", schema: "purchases");
        }
    }
}
