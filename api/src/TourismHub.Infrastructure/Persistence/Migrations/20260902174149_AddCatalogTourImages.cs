using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogTourImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tour_images",
                schema: "catalog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    File = table.Column<string>(type: "jsonb", nullable: false),
                    IsCover = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_tour_images", x => x.Id);
                    table.CheckConstraint("tour_images_sort_order_check", "\"SortOrder\" >= 0");
                    table.ForeignKey(
                        name: "tour_images_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_images_IsActive",
                schema: "catalog",
                table: "tour_images",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_images_TourId",
                schema: "catalog",
                table: "tour_images",
                column: "TourId",
                unique: true,
                filter: "\"IsCover\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_images_TourId_SortOrder",
                schema: "catalog",
                table: "tour_images",
                columns: new[] { "TourId", "SortOrder" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tour_images", schema: "catalog");
        }
    }
}
