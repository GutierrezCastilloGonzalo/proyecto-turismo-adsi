using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCalculatedBasePriceToTourTariffs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CalculatedBasePrice",
                schema: "pricing",
                table: "tour_tariffs",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true
            );

            // Los tarifarios que ya se guardaron como Calculated tienen su valor calculado en
            // BasePrice: se copia para que la referencia no arranque vacía.
            migrationBuilder.Sql(
                """
                UPDATE pricing.tour_tariffs
                SET "CalculatedBasePrice" = "BasePrice"
                WHERE "BasePriceSource" = 'Calculated';
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CalculatedBasePrice",
                schema: "pricing",
                table: "tour_tariffs"
            );
        }
    }
}
