using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourCategoriesDestinationsAndTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "destinations",
                schema: "catalog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_destinations", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "tags",
                schema: "catalog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_tags", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_categories",
                schema: "catalog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_tour_categories", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_destination_links",
                schema: "catalog",
                columns: table => new
                {
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    DestinationId = table.Column<Guid>(type: "uuid", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_tour_destination_links",
                        x => new { x.TourId, x.DestinationId }
                    );
                    table.ForeignKey(
                        name: "tour_destination_links_destination_fkey",
                        column: x => x.DestinationId,
                        principalSchema: "catalog",
                        principalTable: "destinations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_destination_links_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_tag_links",
                schema: "catalog",
                columns: table => new
                {
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tour_tag_links", x => new { x.TourId, x.TagId });
                    table.ForeignKey(
                        name: "tour_tag_links_tag_fkey",
                        column: x => x.TagId,
                        principalSchema: "catalog",
                        principalTable: "tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_tag_links_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_category_links",
                schema: "catalog",
                columns: table => new
                {
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourCategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_tour_category_links",
                        x => new { x.TourId, x.TourCategoryId }
                    );
                    table.ForeignKey(
                        name: "tour_category_links_tour_category_fkey",
                        column: x => x.TourCategoryId,
                        principalSchema: "catalog",
                        principalTable: "tour_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_category_links_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_destinations_IsActive",
                schema: "catalog",
                table: "destinations",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tags_IsActive",
                schema: "catalog",
                table: "tags",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_categories_IsActive",
                schema: "catalog",
                table: "tour_categories",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_category_links_TourCategoryId",
                schema: "catalog",
                table: "tour_category_links",
                column: "TourCategoryId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_destination_links_DestinationId",
                schema: "catalog",
                table: "tour_destination_links",
                column: "DestinationId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_tag_links_TagId",
                schema: "catalog",
                table: "tour_tag_links",
                column: "TagId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tour_category_links", schema: "catalog");

            migrationBuilder.DropTable(name: "tour_destination_links", schema: "catalog");

            migrationBuilder.DropTable(name: "tour_tag_links", schema: "catalog");

            migrationBuilder.DropTable(name: "tour_categories", schema: "catalog");

            migrationBuilder.DropTable(name: "destinations", schema: "catalog");

            migrationBuilder.DropTable(name: "tags", schema: "catalog");
        }
    }
}
