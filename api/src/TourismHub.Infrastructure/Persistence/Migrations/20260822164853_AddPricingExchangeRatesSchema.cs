using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingExchangeRatesSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "pricing");

            migrationBuilder.CreateTable(
                name: "exchange_rates",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RateDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BaseCurrency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false
                    ),
                    TargetCurrency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false
                    ),
                    BuyRate = table.Column<decimal>(
                        type: "numeric(12,6)",
                        precision: 12,
                        scale: 6,
                        nullable: false
                    ),
                    SellRate = table.Column<decimal>(
                        type: "numeric(12,6)",
                        precision: 12,
                        scale: 6,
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
                    table.PrimaryKey("PK_exchange_rates", x => x.Id);
                    table.CheckConstraint("exchange_rates_buy_rate_check", "\"BuyRate\" > 0");
                    table.CheckConstraint(
                        "exchange_rates_currencies_check",
                        "\"BaseCurrency\" <> \"TargetCurrency\""
                    );
                    table.CheckConstraint("exchange_rates_sell_rate_check", "\"SellRate\" > 0");
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_IsActive",
                schema: "pricing",
                table: "exchange_rates",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_RateDate_BaseCurrency_TargetCurrency",
                schema: "pricing",
                table: "exchange_rates",
                columns: new[] { "RateDate", "BaseCurrency", "TargetCurrency" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "exchange_rates", schema: "pricing");
        }
    }
}
