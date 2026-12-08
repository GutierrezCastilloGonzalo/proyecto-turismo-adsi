using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSuppliersSupplierCategoriesSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "suppliers");

            migrationBuilder.CreateTable(
                name: "supplier_categories",
                schema: "suppliers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(
                        type: "character varying(150)",
                        maxLength: 150,
                        nullable: false
                    ),
                    ColorHex = table.Column<string>(
                        type: "character varying(7)",
                        maxLength: 7,
                        nullable: true
                    ),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    UpdatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    DeletedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_categories", x => x.Id);
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_supplier_categories_IsActive",
                schema: "suppliers",
                table: "supplier_categories",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_supplier_categories_Name",
                schema: "suppliers",
                table: "supplier_categories",
                column: "Name",
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "supplier_categories", schema: "suppliers");
        }
    }
}
