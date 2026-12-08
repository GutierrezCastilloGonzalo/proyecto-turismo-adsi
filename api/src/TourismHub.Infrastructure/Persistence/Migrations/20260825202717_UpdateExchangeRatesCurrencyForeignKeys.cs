using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateExchangeRatesCurrencyForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM pricing.exchange_rates;");

            migrationBuilder.DropIndex(
                name: "IX_exchange_rates_RateDate_BaseCurrency_TargetCurrency",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropCheckConstraint(
                name: "exchange_rates_currencies_check",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropColumn(
                name: "BaseCurrency",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropColumn(
                name: "TargetCurrency",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.AddColumn<Guid>(
                name: "BaseCurrencyId",
                schema: "pricing",
                table: "exchange_rates",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000")
            );

            migrationBuilder.AddColumn<Guid>(
                name: "TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rates",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000")
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_BaseCurrencyId",
                schema: "pricing",
                table: "exchange_rates",
                column: "BaseCurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_RateDate",
                schema: "pricing",
                table: "exchange_rates",
                column: "RateDate"
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_RateDate_BaseCurrencyId_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rates",
                columns: new[] { "RateDate", "BaseCurrencyId", "TargetCurrencyId" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rates",
                column: "TargetCurrencyId"
            );

            migrationBuilder.AddCheckConstraint(
                name: "exchange_rates_currencies_check",
                schema: "pricing",
                table: "exchange_rates",
                sql: "\"BaseCurrencyId\" <> \"TargetCurrencyId\""
            );

            migrationBuilder.AddForeignKey(
                name: "exchange_rates_base_currency_fkey",
                schema: "pricing",
                table: "exchange_rates",
                column: "BaseCurrencyId",
                principalSchema: "catalog",
                principalTable: "currencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );

            migrationBuilder.AddForeignKey(
                name: "exchange_rates_target_currency_fkey",
                schema: "pricing",
                table: "exchange_rates",
                column: "TargetCurrencyId",
                principalSchema: "catalog",
                principalTable: "currencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "exchange_rates_base_currency_fkey",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropForeignKey(
                name: "exchange_rates_target_currency_fkey",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropIndex(
                name: "IX_exchange_rates_BaseCurrencyId",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropIndex(
                name: "IX_exchange_rates_RateDate",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropIndex(
                name: "IX_exchange_rates_RateDate_BaseCurrencyId_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropIndex(
                name: "IX_exchange_rates_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropCheckConstraint(
                name: "exchange_rates_currencies_check",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropColumn(
                name: "BaseCurrencyId",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.DropColumn(
                name: "TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rates"
            );

            migrationBuilder.AddColumn<string>(
                name: "BaseCurrency",
                schema: "pricing",
                table: "exchange_rates",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "TargetCurrency",
                schema: "pricing",
                table: "exchange_rates",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_RateDate_BaseCurrency_TargetCurrency",
                schema: "pricing",
                table: "exchange_rates",
                columns: new[] { "RateDate", "BaseCurrency", "TargetCurrency" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.AddCheckConstraint(
                name: "exchange_rates_currencies_check",
                schema: "pricing",
                table: "exchange_rates",
                sql: "\"BaseCurrency\" <> \"TargetCurrency\""
            );
        }
    }
}
