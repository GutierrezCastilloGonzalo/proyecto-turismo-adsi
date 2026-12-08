using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropSortOrderFromVariantAttributes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SortOrder",
                schema: "pricing",
                table: "variant_attributes"
            );

            migrationBuilder.DropColumn(
                name: "SortOrder",
                schema: "pricing",
                table: "variant_attribute_values"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                schema: "pricing",
                table: "variant_attributes",
                type: "integer",
                nullable: false,
                defaultValue: 0
            );

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                schema: "pricing",
                table: "variant_attribute_values",
                type: "integer",
                nullable: false,
                defaultValue: 0
            );
        }
    }
}
