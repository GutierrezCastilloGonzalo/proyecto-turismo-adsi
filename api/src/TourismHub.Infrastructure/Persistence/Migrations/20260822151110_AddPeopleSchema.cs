using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPeopleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "people");

            migrationBuilder.AddColumn<Guid>(
                name: "PersonId",
                schema: "auth",
                table: "accounts",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.CreateTable(
                name: "people",
                schema: "people",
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
                    table.PrimaryKey("PK_people", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "addresses",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(
                        type: "character varying(80)",
                        maxLength: 80,
                        nullable: true
                    ),
                    Line = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    Reference = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: true
                    ),
                    PostalCode = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: true
                    ),
                    UbigeoSunat = table.Column<string>(
                        type: "character varying(6)",
                        maxLength: 6,
                        nullable: true
                    ),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsDocumentAddress = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_addresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_addresses_people_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "people",
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "contact_emails",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: false
                    ),
                    Type = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_contact_emails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_contact_emails_people_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "people",
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "legal_entities",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalName = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: false
                    ),
                    Ruc = table.Column<string>(
                        type: "character varying(11)",
                        maxLength: 11,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_legal_entities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_legal_entities_people_Id",
                        column: x => x.Id,
                        principalSchema: "people",
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "natural_persons",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FirstName = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: false
                    ),
                    FirstLastName = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    SecondLastName = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    DocumentType = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    DocumentNumber = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    NormalizedDocumentNumber = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_natural_persons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_natural_persons_people_Id",
                        column: x => x.Id,
                        principalSchema: "people",
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "phones",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    Type = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_phones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_phones_people_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "people",
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.AddColumn<Guid>(
                name: "PersonId",
                schema: "suppliers",
                table: "suppliers",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.Sql(
                """
                UPDATE suppliers.suppliers SET "PersonId" = gen_random_uuid() WHERE "PersonId" IS NULL;

                INSERT INTO people.people ("Id", "IsActive", "CreatedAt", "UpdatedAt", "DeletedAt")
                SELECT s."PersonId", s."IsActive", s."CreatedAt", s."UpdatedAt", s."DeletedAt"
                FROM suppliers.suppliers s
                WHERE s."PersonId" IS NOT NULL;

                INSERT INTO people.legal_entities ("Id", "LegalName", "Ruc")
                SELECT s."PersonId", s."BusinessName",
                  CASE WHEN length(regexp_replace(coalesce(s."DocumentNumber", ''), '[^0-9]', '', 'g')) = 11
                       THEN regexp_replace(s."DocumentNumber", '[^0-9]', '', 'g')
                       ELSE lpad(replace(s."PersonId"::text, '-', ''), 11, '0')
                  END
                FROM suppliers.suppliers s
                WHERE upper(coalesce(s."DocumentType", '')) = 'RUC';

                INSERT INTO people.natural_persons (
                  "Id", "FirstName", "FirstLastName", "SecondLastName",
                  "DocumentType", "DocumentNumber", "NormalizedDocumentNumber")
                SELECT s."PersonId", s."BusinessName", NULL, NULL,
                  CASE WHEN upper(coalesce(s."DocumentType", '')) = 'PASSPORT' THEN 'Passport' ELSE 'Dni' END,
                  coalesce(nullif(trim(s."DocumentNumber"), ''), 'MIG-' || s."Id"::text),
                  upper(regexp_replace(coalesce(nullif(trim(s."DocumentNumber"), ''), 'MIG' || s."Id"::text), '[^A-Za-z0-9]', '', 'g'))
                FROM suppliers.suppliers s
                WHERE upper(coalesce(s."DocumentType", '')) IS DISTINCT FROM 'RUC';

                INSERT INTO people.phones ("Id", "PersonId", "Number", "Type", "IsPrimary", "IsActive", "CreatedAt")
                SELECT gen_random_uuid(), s."PersonId", s."Phone", 'Mobile', TRUE, TRUE, now()
                FROM suppliers.suppliers s
                WHERE s."Phone" IS NOT NULL AND trim(s."Phone") <> '';

                INSERT INTO people.contact_emails ("Id", "PersonId", "Email", "Type", "IsPrimary", "IsActive", "CreatedAt")
                SELECT gen_random_uuid(), s."PersonId", lower(s."Email"), 'Work', TRUE, TRUE, now()
                FROM suppliers.suppliers s
                WHERE s."Email" IS NOT NULL AND trim(s."Email") <> '';
                """
            );

            migrationBuilder.DropIndex(
                name: "IX_suppliers_BusinessName",
                schema: "suppliers",
                table: "suppliers"
            );

            migrationBuilder.DropColumn(
                name: "BusinessName",
                schema: "suppliers",
                table: "suppliers"
            );

            migrationBuilder.DropColumn(
                name: "DocumentNumber",
                schema: "suppliers",
                table: "suppliers"
            );

            migrationBuilder.DropColumn(
                name: "DocumentType",
                schema: "suppliers",
                table: "suppliers"
            );

            migrationBuilder.DropColumn(name: "Email", schema: "suppliers", table: "suppliers");

            migrationBuilder.DropColumn(name: "Phone", schema: "suppliers", table: "suppliers");

            migrationBuilder.AlterColumn<Guid>(
                name: "PersonId",
                schema: "suppliers",
                table: "suppliers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_PersonId",
                schema: "suppliers",
                table: "suppliers",
                column: "PersonId",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_accounts_PersonId",
                schema: "auth",
                table: "accounts",
                column: "PersonId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_addresses_IsActive",
                schema: "people",
                table: "addresses",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_addresses_PersonId",
                schema: "people",
                table: "addresses",
                column: "PersonId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_contact_emails_IsActive",
                schema: "people",
                table: "contact_emails",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_contact_emails_PersonId",
                schema: "people",
                table: "contact_emails",
                column: "PersonId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_entities_LegalName",
                schema: "people",
                table: "legal_entities",
                column: "LegalName"
            );

            migrationBuilder.CreateIndex(
                name: "IX_legal_entities_Ruc",
                schema: "people",
                table: "legal_entities",
                column: "Ruc",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_natural_persons_DocumentType_NormalizedDocumentNumber",
                schema: "people",
                table: "natural_persons",
                columns: new[] { "DocumentType", "NormalizedDocumentNumber" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_people_IsActive",
                schema: "people",
                table: "people",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_phones_IsActive",
                schema: "people",
                table: "phones",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_phones_PersonId",
                schema: "people",
                table: "phones",
                column: "PersonId"
            );

            migrationBuilder.AddForeignKey(
                name: "suppliers_person_fkey",
                schema: "suppliers",
                table: "suppliers",
                column: "PersonId",
                principalSchema: "people",
                principalTable: "people",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "suppliers_person_fkey",
                schema: "suppliers",
                table: "suppliers"
            );

            migrationBuilder.DropTable(name: "addresses", schema: "people");

            migrationBuilder.DropTable(name: "contact_emails", schema: "people");

            migrationBuilder.DropTable(name: "legal_entities", schema: "people");

            migrationBuilder.DropTable(name: "natural_persons", schema: "people");

            migrationBuilder.DropTable(name: "phones", schema: "people");

            migrationBuilder.DropTable(name: "people", schema: "people");

            migrationBuilder.DropIndex(
                name: "IX_suppliers_PersonId",
                schema: "suppliers",
                table: "suppliers"
            );

            migrationBuilder.DropIndex(
                name: "IX_accounts_PersonId",
                schema: "auth",
                table: "accounts"
            );

            migrationBuilder.DropColumn(name: "PersonId", schema: "suppliers", table: "suppliers");

            migrationBuilder.DropColumn(name: "PersonId", schema: "auth", table: "accounts");

            migrationBuilder.AddColumn<string>(
                name: "BusinessName",
                schema: "suppliers",
                table: "suppliers",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "DocumentNumber",
                schema: "suppliers",
                table: "suppliers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "DocumentType",
                schema: "suppliers",
                table: "suppliers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "suppliers",
                table: "suppliers",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                schema: "suppliers",
                table: "suppliers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_BusinessName",
                schema: "suppliers",
                table: "suppliers",
                column: "BusinessName"
            );
        }
    }
}
