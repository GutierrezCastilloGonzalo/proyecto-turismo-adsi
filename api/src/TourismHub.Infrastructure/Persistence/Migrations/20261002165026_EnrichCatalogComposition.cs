using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnrichCatalogComposition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOptional",
                schema: "catalog",
                table: "tour_services",
                type: "boolean",
                nullable: false,
                defaultValue: false
            );

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                schema: "catalog",
                table: "tour_services",
                type: "integer",
                nullable: false,
                defaultValue: 0
            );

            migrationBuilder.AddColumn<string>(
                name: "ServiceType",
                schema: "catalog",
                table: "services",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "OTHER"
            );

            migrationBuilder.AddCheckConstraint(
                name: "services_service_type_check",
                schema: "catalog",
                table: "services",
                sql: "\"ServiceType\" IN ('TRANSPORT', 'TICKET', 'GUIDE', 'MEAL', 'LODGING', 'OTHER')"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "services_service_type_check",
                schema: "catalog",
                table: "services"
            );

            migrationBuilder.DropColumn(
                name: "IsOptional",
                schema: "catalog",
                table: "tour_services"
            );

            migrationBuilder.DropColumn(
                name: "SortOrder",
                schema: "catalog",
                table: "tour_services"
            );

            migrationBuilder.DropColumn(name: "ServiceType", schema: "catalog", table: "services");
        }
    }
}
