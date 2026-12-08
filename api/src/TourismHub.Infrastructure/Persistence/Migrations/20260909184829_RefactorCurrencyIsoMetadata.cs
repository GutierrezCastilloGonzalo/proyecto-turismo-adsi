using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RefactorCurrencyIsoMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Classification",
                schema: "catalog",
                table: "currencies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Unknown"
            );

            migrationBuilder.AddColumn<bool>(
                name: "IsSalesEnabled",
                schema: "catalog",
                table: "currencies",
                type: "boolean",
                nullable: false,
                defaultValue: true
            );

            migrationBuilder.AddColumn<string>(
                name: "IsoStatus",
                schema: "catalog",
                table: "currencies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Unknown"
            );

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastSyncedAt",
                schema: "catalog",
                table: "currencies",
                type: "timestamp with time zone",
                nullable: true
            );

            migrationBuilder.AddColumn<byte>(
                name: "MinorUnitDigits",
                schema: "catalog",
                table: "currencies",
                type: "smallint",
                nullable: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "NeedsReview",
                schema: "catalog",
                table: "currencies",
                type: "boolean",
                nullable: false,
                defaultValue: false
            );

            migrationBuilder.AddColumn<string>(
                name: "NumericCode",
                schema: "catalog",
                table: "currencies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true
            );

            // Nullable por ahora: se backfillea desde "Name" (columna vieja) antes de exigir NOT NULL,
            // así ninguna moneda existente pierde su nombre en el camino.
            migrationBuilder.AddColumn<string>(
                name: "OfficialName",
                schema: "catalog",
                table: "currencies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "SourceFingerprint",
                schema: "catalog",
                table: "currencies",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true
            );

            migrationBuilder.Sql(
                """
                UPDATE catalog.currencies SET "OfficialName" = "Name" WHERE "OfficialName" IS NULL;
                """
            );

            migrationBuilder.AlterColumn<string>(
                name: "OfficialName",
                schema: "catalog",
                table: "currencies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true
            );

            migrationBuilder.DropColumn(name: "Name", schema: "catalog", table: "currencies");

            migrationBuilder.CreateIndex(
                name: "IX_currencies_IsoStatus",
                schema: "catalog",
                table: "currencies",
                column: "IsoStatus"
            );

            migrationBuilder.CreateIndex(
                name: "IX_currencies_IsSalesEnabled",
                schema: "catalog",
                table: "currencies",
                column: "IsSalesEnabled"
            );

            migrationBuilder.CreateIndex(
                name: "IX_currencies_NeedsReview",
                schema: "catalog",
                table: "currencies",
                column: "NeedsReview"
            );

            migrationBuilder.CreateIndex(
                name: "IX_currencies_NumericCode",
                schema: "catalog",
                table: "currencies",
                column: "NumericCode",
                unique: true,
                filter: "\"NumericCode\" IS NOT NULL"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_currencies_IsoStatus",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropIndex(
                name: "IX_currencies_IsSalesEnabled",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropIndex(
                name: "IX_currencies_NeedsReview",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropIndex(
                name: "IX_currencies_NumericCode",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(
                name: "Classification",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(
                name: "IsSalesEnabled",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(name: "IsoStatus", schema: "catalog", table: "currencies");

            migrationBuilder.DropColumn(
                name: "LastSyncedAt",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(
                name: "MinorUnitDigits",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(
                name: "NeedsReview",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(
                name: "NumericCode",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(
                name: "OfficialName",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.DropColumn(
                name: "SourceFingerprint",
                schema: "catalog",
                table: "currencies"
            );

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "catalog",
                table: "currencies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: ""
            );
        }
    }
}
