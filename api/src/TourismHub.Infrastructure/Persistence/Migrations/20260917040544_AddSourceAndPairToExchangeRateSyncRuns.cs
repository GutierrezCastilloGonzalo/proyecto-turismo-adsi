using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSourceAndPairToExchangeRateSyncRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BaseCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000")
            );

            migrationBuilder.AddColumn<string>(
                name: "SourceName",
                schema: "pricing",
                table: "exchange_rate_sync_runs",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<Guid>(
                name: "TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000")
            );

            // Backfill: todo run existente fue USD/PEN contra el BCRP (única fuente hasta ahora).
            // Sin esto, las FK de abajo fallarían contra el Guid.Empty puesto como default.
            migrationBuilder.Sql(
                """
                UPDATE pricing.exchange_rate_sync_runs r
                SET "SourceName" = 'BCRP',
                    "BaseCurrencyId" = usd."Id",
                    "TargetCurrencyId" = pen."Id"
                FROM catalog.currencies usd, catalog.currencies pen
                WHERE usd."Code" = 'USD' AND pen."Code" = 'PEN';
                """
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rate_sync_runs_BaseCurrencyId_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs",
                columns: new[] { "BaseCurrencyId", "TargetCurrencyId" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rate_sync_runs_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs",
                column: "TargetCurrencyId"
            );

            migrationBuilder.AddForeignKey(
                name: "exchange_rate_sync_runs_base_currency_fkey",
                schema: "pricing",
                table: "exchange_rate_sync_runs",
                column: "BaseCurrencyId",
                principalSchema: "catalog",
                principalTable: "currencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );

            migrationBuilder.AddForeignKey(
                name: "exchange_rate_sync_runs_target_currency_fkey",
                schema: "pricing",
                table: "exchange_rate_sync_runs",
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
                name: "exchange_rate_sync_runs_base_currency_fkey",
                schema: "pricing",
                table: "exchange_rate_sync_runs"
            );

            migrationBuilder.DropForeignKey(
                name: "exchange_rate_sync_runs_target_currency_fkey",
                schema: "pricing",
                table: "exchange_rate_sync_runs"
            );

            migrationBuilder.DropIndex(
                name: "IX_exchange_rate_sync_runs_BaseCurrencyId_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs"
            );

            migrationBuilder.DropIndex(
                name: "IX_exchange_rate_sync_runs_TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs"
            );

            migrationBuilder.DropColumn(
                name: "BaseCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs"
            );

            migrationBuilder.DropColumn(
                name: "SourceName",
                schema: "pricing",
                table: "exchange_rate_sync_runs"
            );

            migrationBuilder.DropColumn(
                name: "TargetCurrencyId",
                schema: "pricing",
                table: "exchange_rate_sync_runs"
            );
        }
    }
}
