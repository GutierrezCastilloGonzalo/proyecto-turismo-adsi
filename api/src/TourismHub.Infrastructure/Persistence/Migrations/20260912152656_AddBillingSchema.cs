using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBillingSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "billing");

            migrationBuilder.CreateTable(
                name: "payment_holders",
                schema: "billing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: false
                    ),
                    AssignedAmount = table.Column<decimal>(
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
                    table.PrimaryKey("PK_payment_holders", x => x.Id);
                    table.CheckConstraint(
                        "payment_holders_assigned_amount_check",
                        "\"AssignedAmount\" > 0"
                    );
                    table.ForeignKey(
                        name: "payment_holders_booking_fkey",
                        column: x => x.BookingId,
                        principalSchema: "sales",
                        principalTable: "bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "payments",
                schema: "billing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentHolderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReversesPaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Amount = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    Currency = table.Column<string>(
                        type: "character(3)",
                        fixedLength: true,
                        maxLength: 3,
                        nullable: false
                    ),
                    ExchangeRate = table.Column<decimal>(
                        type: "numeric(18,6)",
                        precision: 18,
                        scale: 6,
                        nullable: false
                    ),
                    ConvertedAmount = table.Column<decimal>(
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
                    ReceiptUrl = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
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
                    table.PrimaryKey("PK_payments", x => x.Id);
                    table.CheckConstraint("payments_amount_check", "\"Amount\" > 0");
                    table.CheckConstraint("payments_exchange_rate_check", "\"ExchangeRate\" > 0");
                    table.CheckConstraint(
                        "payments_reverses_self_check",
                        "\"ReversesPaymentId\" IS NULL OR \"ReversesPaymentId\" <> \"Id\""
                    );
                    table.ForeignKey(
                        name: "payments_payment_holder_fkey",
                        column: x => x.PaymentHolderId,
                        principalSchema: "billing",
                        principalTable: "payment_holders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "payments_reverses_payment_fkey",
                        column: x => x.ReversesPaymentId,
                        principalSchema: "billing",
                        principalTable: "payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_payment_holders_BookingId",
                schema: "billing",
                table: "payment_holders",
                column: "BookingId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_payment_holders_IsActive",
                schema: "billing",
                table: "payment_holders",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_payments_IsActive",
                schema: "billing",
                table: "payments",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_payments_PaymentDate",
                schema: "billing",
                table: "payments",
                column: "PaymentDate"
            );

            migrationBuilder.CreateIndex(
                name: "IX_payments_PaymentHolderId",
                schema: "billing",
                table: "payments",
                column: "PaymentHolderId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_payments_ReversesPaymentId",
                schema: "billing",
                table: "payments",
                column: "ReversesPaymentId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "payments", schema: "billing");

            migrationBuilder.DropTable(name: "payment_holders", schema: "billing");
        }
    }
}
