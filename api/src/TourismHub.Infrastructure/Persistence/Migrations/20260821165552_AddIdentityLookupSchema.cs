using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIdentityLookupSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "identity_lookup");

            migrationBuilder.CreateTable(
                name: "natural_person_cache",
                schema: "identity_lookup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Dni = table.Column<string>(
                        type: "character varying(8)",
                        maxLength: 8,
                        nullable: false
                    ),
                    Names = table.Column<string>(
                        type: "character varying(150)",
                        maxLength: 150,
                        nullable: false
                    ),
                    PaternalSurname = table.Column<string>(
                        type: "character varying(150)",
                        maxLength: 150,
                        nullable: false
                    ),
                    MaternalSurname = table.Column<string>(
                        type: "character varying(150)",
                        maxLength: 150,
                        nullable: false
                    ),
                    Name = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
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
                    table.PrimaryKey("PK_natural_person_cache", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "sunat_contributor_cache",
                schema: "identity_lookup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Ruc = table.Column<string>(
                        type: "character varying(11)",
                        maxLength: 11,
                        nullable: false
                    ),
                    BusinessName = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: true
                    ),
                    TradeName = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: true
                    ),
                    ContributorType = table.Column<string>(
                        type: "character varying(60)",
                        maxLength: 60,
                        nullable: true
                    ),
                    RegistrationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ActivityStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    Condition = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    Address = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    FullAddress = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    Department = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    Province = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    District = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    UbigeoSunat = table.Column<string>(
                        type: "character varying(10)",
                        maxLength: 10,
                        nullable: true
                    ),
                    CpeEmissionSystem = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    AccountingSystem = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    EconomicActivities = table.Column<string>(type: "jsonb", nullable: false),
                    AuthorizedPrintedReceipts = table.Column<string>(
                        type: "jsonb",
                        nullable: false
                    ),
                    ElectronicEmissionSystems = table.Column<string>(
                        type: "jsonb",
                        nullable: false
                    ),
                    ElectronicEmitterSince = table.Column<DateOnly>(type: "date", nullable: true),
                    ElectronicReceipts = table.Column<string>(type: "jsonb", nullable: false),
                    PleAffiliatedSince = table.Column<DateOnly>(type: "date", nullable: true),
                    SunatPadrones = table.Column<string>(type: "jsonb", nullable: false),
                    IsWithholdingAgent = table.Column<string>(
                        type: "character varying(10)",
                        maxLength: 10,
                        nullable: true
                    ),
                    IsPerceptionAgent = table.Column<string>(
                        type: "character varying(10)",
                        maxLength: 10,
                        nullable: true
                    ),
                    IsFuelPerceptionAgent = table.Column<string>(
                        type: "character varying(10)",
                        maxLength: 10,
                        nullable: true
                    ),
                    IsGoodTaxpayer = table.Column<string>(
                        type: "character varying(10)",
                        maxLength: 10,
                        nullable: true
                    ),
                    LastSunatSyncAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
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
                    table.PrimaryKey("PK_sunat_contributor_cache", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "legal_establishment_cache",
                schema: "identity_lookup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SunatCode = table.Column<string>(
                        type: "character varying(10)",
                        maxLength: 10,
                        nullable: false
                    ),
                    Category = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    EstablishmentType = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: true
                    ),
                    EstablishmentTypeRaw = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: true
                    ),
                    Address = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    FullAddress = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    Department = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    Province = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    District = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    UbigeoSunat = table.Column<string>(
                        type: "character varying(10)",
                        maxLength: 10,
                        nullable: true
                    ),
                    EconomicActivity = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: true
                    ),
                    SunatContributorCacheId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_legal_establishment_cache", x => x.Id);
                    table.ForeignKey(
                        name: "FK_legal_establishment_cache_sunat_contributor_cache_SunatCont~",
                        column: x => x.SunatContributorCacheId,
                        principalSchema: "identity_lookup",
                        principalTable: "sunat_contributor_cache",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "legal_representative_cache",
                schema: "identity_lookup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: true
                    ),
                    DocumentNumber = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: true
                    ),
                    Name = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: true
                    ),
                    Position = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: true
                    ),
                    DateFrom = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: true
                    ),
                    SunatContributorCacheId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_legal_representative_cache", x => x.Id);
                    table.ForeignKey(
                        name: "FK_legal_representative_cache_sunat_contributor_cache_SunatCon~",
                        column: x => x.SunatContributorCacheId,
                        principalSchema: "identity_lookup",
                        principalTable: "sunat_contributor_cache",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_establishment_cache_IsActive",
                schema: "identity_lookup",
                table: "legal_establishment_cache",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_establishment_cache_SunatContributorCacheId",
                schema: "identity_lookup",
                table: "legal_establishment_cache",
                column: "SunatContributorCacheId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_establishment_cache_SunatContributorCacheId_SunatCode",
                schema: "identity_lookup",
                table: "legal_establishment_cache",
                columns: new[] { "SunatContributorCacheId", "SunatCode" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_representative_cache_DocumentNumber",
                schema: "identity_lookup",
                table: "legal_representative_cache",
                column: "DocumentNumber"
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_representative_cache_IsActive",
                schema: "identity_lookup",
                table: "legal_representative_cache",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_representative_cache_SunatContributorCacheId",
                schema: "identity_lookup",
                table: "legal_representative_cache",
                column: "SunatContributorCacheId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_natural_person_cache_Dni",
                schema: "identity_lookup",
                table: "natural_person_cache",
                column: "Dni",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_natural_person_cache_IsActive",
                schema: "identity_lookup",
                table: "natural_person_cache",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_natural_person_cache_Name",
                schema: "identity_lookup",
                table: "natural_person_cache",
                column: "Name"
            );

            migrationBuilder.CreateIndex(
                name: "IX_sunat_contributor_cache_BusinessName",
                schema: "identity_lookup",
                table: "sunat_contributor_cache",
                column: "BusinessName"
            );

            migrationBuilder.CreateIndex(
                name: "IX_sunat_contributor_cache_IsActive",
                schema: "identity_lookup",
                table: "sunat_contributor_cache",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_sunat_contributor_cache_Ruc",
                schema: "identity_lookup",
                table: "sunat_contributor_cache",
                column: "Ruc",
                unique: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "legal_establishment_cache",
                schema: "identity_lookup"
            );

            migrationBuilder.DropTable(
                name: "legal_representative_cache",
                schema: "identity_lookup"
            );

            migrationBuilder.DropTable(name: "natural_person_cache", schema: "identity_lookup");

            migrationBuilder.DropTable(name: "sunat_contributor_cache", schema: "identity_lookup");
        }
    }
}
