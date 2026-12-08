using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCalculatedGroupCostToTourTariffs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CalculatedGroupCost",
                schema: "pricing",
                table: "tour_tariffs",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CalculatedGroupCost",
                schema: "pricing",
                table: "tour_tariffs"
            );
        }
    }
}
