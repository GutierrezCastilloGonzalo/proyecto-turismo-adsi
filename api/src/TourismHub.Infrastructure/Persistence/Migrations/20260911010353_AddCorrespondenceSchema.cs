using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCorrespondenceSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "correspondence");

            migrationBuilder.CreateTable(
                name: "data_protection_keys",
                schema: "setup",
                columns: table => new
                {
                    Id = table
                        .Column<int>(type: "integer", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    FriendlyName = table.Column<string>(type: "text", nullable: true),
                    Xml = table.Column<string>(type: "text", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_data_protection_keys", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "email_attachments",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(
                        type: "character varying(260)",
                        maxLength: 260,
                        nullable: false
                    ),
                    ContentType = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageUrl = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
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
                    table.PrimaryKey("PK_email_attachments", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "email_messages",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ThreadId = table.Column<Guid>(type: "uuid", nullable: false),
                    MailboxAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Direction = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    ProviderMessageId = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    InReplyTo = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    FromAddress = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: false
                    ),
                    ToAddress = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: false
                    ),
                    Subject = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: false
                    ),
                    BodyText = table.Column<string>(
                        type: "character varying(20000)",
                        maxLength: 20000,
                        nullable: false
                    ),
                    BodyHtml = table.Column<string>(
                        type: "character varying(50000)",
                        maxLength: 50000,
                        nullable: true
                    ),
                    SentAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    ErrorMessage = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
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
                    table.PrimaryKey("PK_email_messages", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "email_threads",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MailboxAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ParticipantEmail = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: false
                    ),
                    Subject = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: true
                    ),
                    LastMessageAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    UnreadCount = table.Column<int>(
                        type: "integer",
                        nullable: false,
                        defaultValue: 0
                    ),
                    IsArchived = table.Column<bool>(
                        type: "boolean",
                        nullable: false,
                        defaultValue: false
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
                    table.PrimaryKey("PK_email_threads", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "mailbox_accounts",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmailAddress = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: false
                    ),
                    Provider = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    EncryptedAppPassword = table.Column<string>(
                        type: "character varying(4000)",
                        maxLength: 4000,
                        nullable: false
                    ),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    LastSyncUid = table.Column<long>(type: "bigint", nullable: true),
                    LastSyncedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    LastError = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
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
                    table.PrimaryKey("PK_mailbox_accounts", x => x.Id);
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_attachments_IsActive",
                schema: "correspondence",
                table: "email_attachments",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_attachments_MessageId",
                schema: "correspondence",
                table: "email_attachments",
                column: "MessageId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_messages_IsActive",
                schema: "correspondence",
                table: "email_messages",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_messages_MailboxAccountId_ProviderMessageId",
                schema: "correspondence",
                table: "email_messages",
                columns: new[] { "MailboxAccountId", "ProviderMessageId" },
                unique: true,
                filter: "\"IsActive\" = TRUE AND \"ProviderMessageId\" IS NOT NULL"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_messages_ThreadId_CreatedAt",
                schema: "correspondence",
                table: "email_messages",
                columns: new[] { "ThreadId", "CreatedAt" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_threads_IsActive",
                schema: "correspondence",
                table: "email_threads",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_threads_MailboxAccountId_LastMessageAt",
                schema: "correspondence",
                table: "email_threads",
                columns: new[] { "MailboxAccountId", "LastMessageAt" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_threads_MailboxAccountId_ParticipantEmail",
                schema: "correspondence",
                table: "email_threads",
                columns: new[] { "MailboxAccountId", "ParticipantEmail" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_mailbox_accounts_AccountId",
                schema: "correspondence",
                table: "mailbox_accounts",
                column: "AccountId",
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );

            migrationBuilder.CreateIndex(
                name: "IX_mailbox_accounts_IsActive",
                schema: "correspondence",
                table: "mailbox_accounts",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_mailbox_accounts_Status",
                schema: "correspondence",
                table: "mailbox_accounts",
                column: "Status"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "data_protection_keys", schema: "setup");

            migrationBuilder.DropTable(name: "email_attachments", schema: "correspondence");

            migrationBuilder.DropTable(name: "email_messages", schema: "correspondence");

            migrationBuilder.DropTable(name: "email_threads", schema: "correspondence");

            migrationBuilder.DropTable(name: "mailbox_accounts", schema: "correspondence");
        }
    }
}
