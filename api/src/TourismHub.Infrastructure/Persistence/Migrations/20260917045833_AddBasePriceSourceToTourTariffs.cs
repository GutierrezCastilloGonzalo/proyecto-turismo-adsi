using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBasePriceSourceToTourTariffs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BasePriceSource",
                schema: "pricing",
                table: "tour_tariffs",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Manual"
            );

            migrationBuilder.AddCheckConstraint(
                name: "tour_tariffs_base_price_source_check",
                schema: "pricing",
                table: "tour_tariffs",
                sql: "\"BasePriceSource\" IN ('Manual', 'Calculated')"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "tour_tariffs_base_price_source_check",
                schema: "pricing",
                table: "tour_tariffs"
            );

            migrationBuilder.DropColumn(
                name: "BasePriceSource",
                schema: "pricing",
                table: "tour_tariffs"
            );
        }
    }
}
