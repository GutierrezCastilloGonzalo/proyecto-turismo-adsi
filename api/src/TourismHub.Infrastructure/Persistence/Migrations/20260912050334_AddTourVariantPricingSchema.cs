using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourVariantPricingSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tour_tariffs",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    BasePrice = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
                    ),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_tour_tariffs", x => x.Id);
                    table.CheckConstraint("tour_tariffs_base_price_check", "\"BasePrice\" >= 0");
                    table.ForeignKey(
                        name: "tour_tariffs_currency_fkey",
                        column: x => x.CurrencyId,
                        principalSchema: "catalog",
                        principalTable: "currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_tariffs_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_variants",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    CombinationSignature = table.Column<string>(
                        type: "character varying(512)",
                        maxLength: 512,
                        nullable: false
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
                    table.PrimaryKey("PK_tour_variants", x => x.Id);
                    table.ForeignKey(
                        name: "tour_variants_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "variant_attributes",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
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
                    table.PrimaryKey("PK_variant_attributes", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "variant_price_tiers",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourVariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    MinPax = table.Column<int>(type: "integer", nullable: false),
                    MaxPax = table.Column<int>(type: "integer", nullable: false),
                    PricePerPax = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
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
                    table.PrimaryKey("PK_variant_price_tiers", x => x.Id);
                    table.CheckConstraint(
                        "variant_price_tiers_pax_check",
                        "\"MinPax\" > 0 AND \"MaxPax\" >= \"MinPax\""
                    );
                    table.CheckConstraint(
                        "variant_price_tiers_price_check",
                        "\"PricePerPax\" >= 0"
                    );
                    table.ForeignKey(
                        name: "variant_price_tiers_variant_fkey",
                        column: x => x.TourVariantId,
                        principalSchema: "pricing",
                        principalTable: "tour_variants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_attribute_lines",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantAttributeId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreationMode = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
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
                    table.PrimaryKey("PK_tour_attribute_lines", x => x.Id);
                    table.ForeignKey(
                        name: "tour_attribute_lines_attribute_fkey",
                        column: x => x.VariantAttributeId,
                        principalSchema: "pricing",
                        principalTable: "variant_attributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_attribute_lines_tour_fkey",
                        column: x => x.TourId,
                        principalSchema: "catalog",
                        principalTable: "tours",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "variant_attribute_values",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantAttributeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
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
                    table.PrimaryKey("PK_variant_attribute_values", x => x.Id);
                    table.ForeignKey(
                        name: "variant_attribute_values_attribute_fkey",
                        column: x => x.VariantAttributeId,
                        principalSchema: "pricing",
                        principalTable: "variant_attributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_attribute_values",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourAttributeLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantAttributeValueId = table.Column<Guid>(type: "uuid", nullable: false),
                    PriceExtra = table.Column<decimal>(
                        type: "numeric(12,2)",
                        precision: 12,
                        scale: 2,
                        nullable: false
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
                    table.PrimaryKey("PK_tour_attribute_values", x => x.Id);
                    table.ForeignKey(
                        name: "tour_attribute_values_line_fkey",
                        column: x => x.TourAttributeLineId,
                        principalSchema: "pricing",
                        principalTable: "tour_attribute_lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "tour_attribute_values_value_fkey",
                        column: x => x.VariantAttributeValueId,
                        principalSchema: "pricing",
                        principalTable: "variant_attribute_values",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tour_variant_values",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourVariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourAttributeValueId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantAttributeId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_tour_variant_values", x => x.Id);
                    table.ForeignKey(
                        name: "tour_variant_values_attribute_fkey",
                        column: x => x.VariantAttributeId,
                        principalSchema: "pricing",
                        principalTable: "variant_attributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_variant_values_tour_value_fkey",
                        column: x => x.TourAttributeValueId,
                        principalSchema: "pricing",
                        principalTable: "tour_attribute_values",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "tour_variant_values_variant_fkey",
                        column: x => x.TourVariantId,
                        principalSchema: "pricing",
                        principalTable: "tour_variants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_attribute_lines_IsActive",
                schema: "pricing",
                table: "tour_attribute_lines",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_attribute_lines_TourId_VariantAttributeId",
                schema: "pricing",
                table: "tour_attribute_lines",
                columns: new[] { "TourId", "VariantAttributeId" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_attribute_lines_VariantAttributeId",
                schema: "pricing",
                table: "tour_attribute_lines",
                column: "VariantAttributeId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_attribute_values_IsActive",
                schema: "pricing",
                table: "tour_attribute_values",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_attribute_values_TourAttributeLineId_VariantAttributeV~",
                schema: "pricing",
                table: "tour_attribute_values",
                columns: new[] { "TourAttributeLineId", "VariantAttributeValueId" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_attribute_values_VariantAttributeValueId",
                schema: "pricing",
                table: "tour_attribute_values",
                column: "VariantAttributeValueId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_tariffs_CurrencyId",
                schema: "pricing",
                table: "tour_tariffs",
                column: "CurrencyId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_tariffs_IsActive",
                schema: "pricing",
                table: "tour_tariffs",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_tariffs_TourId",
                schema: "pricing",
                table: "tour_tariffs",
                column: "TourId",
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_variant_values_IsActive",
                schema: "pricing",
                table: "tour_variant_values",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_variant_values_TourAttributeValueId",
                schema: "pricing",
                table: "tour_variant_values",
                column: "TourAttributeValueId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_variant_values_TourVariantId_VariantAttributeId",
                schema: "pricing",
                table: "tour_variant_values",
                columns: new[] { "TourVariantId", "VariantAttributeId" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_variant_values_VariantAttributeId",
                schema: "pricing",
                table: "tour_variant_values",
                column: "VariantAttributeId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_variants_IsActive",
                schema: "pricing",
                table: "tour_variants",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_tour_variants_TourId_CombinationSignature",
                schema: "pricing",
                table: "tour_variants",
                columns: new[] { "TourId", "CombinationSignature" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_variant_attribute_values_IsActive",
                schema: "pricing",
                table: "variant_attribute_values",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_variant_attribute_values_VariantAttributeId_Code",
                schema: "pricing",
                table: "variant_attribute_values",
                columns: new[] { "VariantAttributeId", "Code" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_variant_attributes_Code",
                schema: "pricing",
                table: "variant_attributes",
                column: "Code",
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_variant_attributes_IsActive",
                schema: "pricing",
                table: "variant_attributes",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_variant_price_tiers_IsActive",
                schema: "pricing",
                table: "variant_price_tiers",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_variant_price_tiers_TourVariantId_MinPax",
                schema: "pricing",
                table: "variant_price_tiers",
                columns: new[] { "TourVariantId", "MinPax" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tour_tariffs", schema: "pricing");

            migrationBuilder.DropTable(name: "tour_variant_values", schema: "pricing");

            migrationBuilder.DropTable(name: "variant_price_tiers", schema: "pricing");

            migrationBuilder.DropTable(name: "tour_attribute_values", schema: "pricing");

            migrationBuilder.DropTable(name: "tour_variants", schema: "pricing");

            migrationBuilder.DropTable(name: "tour_attribute_lines", schema: "pricing");

            migrationBuilder.DropTable(name: "variant_attribute_values", schema: "pricing");

            migrationBuilder.DropTable(name: "variant_attributes", schema: "pricing");
        }
    }
}
