using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkMoneyTablesToCurrencies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "suppliers",
                table: "supplier_services",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "pricing",
                table: "rate_supplements",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.Sql(
                """
                UPDATE suppliers.supplier_services AS ss
                SET "CurrencyId" = c."Id"
                FROM catalog.currencies AS c
                WHERE UPPER(ss."Currency") = c."Code" AND c."IsActive" = TRUE;

                UPDATE suppliers.supplier_services AS ss
                SET "CurrencyId" = c."Id"
                FROM catalog.currencies AS c
                WHERE ss."CurrencyId" IS NULL AND UPPER(ss."Currency") = c."Code";

                UPDATE pricing.rate_supplements AS rs
                SET "CurrencyId" = c."Id"
                FROM catalog.currencies AS c
                WHERE UPPER(rs."Currency") = c."Code" AND c."IsActive" = TRUE;

                UPDATE pricing.rate_supplements AS rs
                SET "CurrencyId" = c."Id"
                FROM catalog.currencies AS c
                WHERE rs."CurrencyId" IS NULL AND UPPER(rs."Currency") = c."Code";
                """
            );

            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM suppliers.supplier_services WHERE "CurrencyId" IS NULL
                    ) OR EXISTS (
                        SELECT 1 FROM pricing.rate_supplements WHERE "CurrencyId" IS NULL
                    ) THEN
                        RAISE EXCEPTION 'Hay filas de dinero sin moneda en catalog.currencies. Sembrar PEN/USD y reintentar.';
                    END IF;
                END $$;
                """
            );

            migrationBuilder.AlterColumn<Guid>(
                name: "CurrencyId",
                schema: "suppliers",
                table: "supplier_services",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true
            );

            migrationBuilder.AlterColumn<Guid>(
                name: "CurrencyId",
                schema: "pricing",
                table: "rate_supplements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true
            );

            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "suppliers",
                table: "supplier_services"
            );

            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "pricing",
                table: "rate_supplements"
            );

            migrationBuilder.CreateIndex(
                name: "IX_supplier_services_CurrencyId",
                schema: "suppliers",
                table: "supplier_services",
                column: "CurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_rate_supplements_CurrencyId",
                schema: "pricing",
                table: "rate_supplements",
                column: "CurrencyId"
            );

            migrationBuilder.AddForeignKey(
                name: "rate_supplements_currency_fkey",
                schema: "pricing",
                table: "rate_supplements",
                column: "CurrencyId",
                principalSchema: "catalog",
                principalTable: "currencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );

            migrationBuilder.AddForeignKey(
                name: "supplier_services_currency_fkey",
                schema: "suppliers",
                table: "supplier_services",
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
                name: "rate_supplements_currency_fkey",
                schema: "pricing",
                table: "rate_supplements"
            );

            migrationBuilder.DropForeignKey(
                name: "supplier_services_currency_fkey",
                schema: "suppliers",
                table: "supplier_services"
            );

            migrationBuilder.DropIndex(
                name: "IX_supplier_services_CurrencyId",
                schema: "suppliers",
                table: "supplier_services"
            );

            migrationBuilder.DropIndex(
                name: "IX_rate_supplements_CurrencyId",
                schema: "pricing",
                table: "rate_supplements"
            );

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                schema: "suppliers",
                table: "supplier_services",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "PEN"
            );

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                schema: "pricing",
                table: "rate_supplements",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "USD"
            );

            migrationBuilder.Sql(
                """
                UPDATE suppliers.supplier_services AS ss
                SET "Currency" = c."Code"
                FROM catalog.currencies AS c
                WHERE c."Id" = ss."CurrencyId";

                UPDATE pricing.rate_supplements AS rs
                SET "Currency" = c."Code"
                FROM catalog.currencies AS c
                WHERE c."Id" = rs."CurrencyId";
                """
            );

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "suppliers",
                table: "supplier_services"
            );

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "pricing",
                table: "rate_supplements"
            );
        }
    }
}
