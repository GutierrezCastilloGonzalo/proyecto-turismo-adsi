using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonChildActiveShadowColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_natural_persons_DocumentType_NormalizedDocumentNumber",
                schema: "people",
                table: "natural_persons"
            );

            migrationBuilder.DropIndex(
                name: "IX_legal_entities_Ruc",
                schema: "people",
                table: "legal_entities"
            );

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "people",
                table: "natural_persons",
                type: "boolean",
                nullable: false,
                defaultValue: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "people",
                table: "legal_entities",
                type: "boolean",
                nullable: false,
                defaultValue: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_natural_persons_DocumentType_NormalizedDocumentNumber",
                schema: "people",
                table: "natural_persons",
                columns: new[] { "DocumentType", "NormalizedDocumentNumber" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_entities_Ruc",
                schema: "people",
                table: "legal_entities",
                column: "Ruc",
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_natural_persons_DocumentType_NormalizedDocumentNumber",
                schema: "people",
                table: "natural_persons"
            );

            migrationBuilder.DropIndex(
                name: "IX_legal_entities_Ruc",
                schema: "people",
                table: "legal_entities"
            );

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "people",
                table: "natural_persons"
            );

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "people",
                table: "legal_entities"
            );

            migrationBuilder.CreateIndex(
                name: "IX_natural_persons_DocumentType_NormalizedDocumentNumber",
                schema: "people",
                table: "natural_persons",
                columns: new[] { "DocumentType", "NormalizedDocumentNumber" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_entities_Ruc",
                schema: "people",
                table: "legal_entities",
                column: "Ruc",
                unique: true
            );
        }
    }
}
