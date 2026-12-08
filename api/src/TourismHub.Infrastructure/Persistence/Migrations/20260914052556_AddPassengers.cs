using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPassengers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "passengers");

            migrationBuilder.CreateTable(
                name: "passengers",
                schema: "passengers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: false
                    ),
                    Nationality = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: true
                    ),
                    DocumentType = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: true
                    ),
                    DocumentNumber = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: true
                    ),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PickupLocation = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: true
                    ),
                    DietaryRestrictions = table.Column<string>(type: "text", nullable: true),
                    MedicalNotes = table.Column<string>(type: "text", nullable: true),
                    EmergencyContactName = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: true
                    ),
                    EmergencyContactPhone = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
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
                    table.PrimaryKey("PK_passengers", x => x.Id);
                    table.CheckConstraint(
                        "passengers_birth_date_check",
                        "\"BirthDate\" IS NULL OR \"BirthDate\" <= CURRENT_DATE"
                    );
                    table.CheckConstraint(
                        "passengers_document_pair_check",
                        "(\"DocumentType\" IS NULL AND \"DocumentNumber\" IS NULL) OR (\"DocumentType\" IS NOT NULL AND \"DocumentNumber\" IS NOT NULL)"
                    );
                    table.ForeignKey(
                        name: "passengers_booking_item_fkey",
                        column: x => x.BookingItemId,
                        principalSchema: "sales",
                        principalTable: "booking_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_passengers_BookingItemId",
                schema: "passengers",
                table: "passengers",
                column: "BookingItemId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_passengers_IsActive",
                schema: "passengers",
                table: "passengers",
                column: "IsActive"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "passengers", schema: "passengers");
        }
    }
}
