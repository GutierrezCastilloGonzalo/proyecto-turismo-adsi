using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRateCurrencyId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Currency", schema: "pricing", table: "rates");

            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "pricing",
                table: "rates",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000")
            );

            migrationBuilder.CreateIndex(
                name: "IX_rates_CurrencyId",
                schema: "pricing",
                table: "rates",
                column: "CurrencyId"
            );

            migrationBuilder.AddForeignKey(
                name: "rates_currency_fkey",
                schema: "pricing",
                table: "rates",
                column: "CurrencyId",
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
                name: "rates_currency_fkey",
                schema: "pricing",
                table: "rates"
            );

            migrationBuilder.DropIndex(
                name: "IX_rates_CurrencyId",
                schema: "pricing",
                table: "rates"
            );

            migrationBuilder.DropColumn(name: "CurrencyId", schema: "pricing", table: "rates");

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                schema: "pricing",
                table: "rates",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "USD"
            );
        }
    }
}
