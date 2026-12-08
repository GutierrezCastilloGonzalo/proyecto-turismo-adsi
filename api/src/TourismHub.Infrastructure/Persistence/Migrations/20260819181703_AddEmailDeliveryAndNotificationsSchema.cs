using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailDeliveryAndNotificationsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "email_delivery");

            migrationBuilder.EnsureSchema(name: "notifications");

            migrationBuilder.CreateTable(
                name: "email_outbox_messages",
                schema: "email_delivery",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    MessageTypeCode = table.Column<string>(
                        type: "character varying(80)",
                        maxLength: 80,
                        nullable: true
                    ),
                    MessageTypeLabel = table.Column<string>(
                        type: "character varying(120)",
                        maxLength: 120,
                        nullable: true
                    ),
                    RelatedEntityType = table.Column<string>(
                        type: "character varying(80)",
                        maxLength: 80,
                        nullable: true
                    ),
                    RelatedEntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeduplicationKey = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    Recipient = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: true
                    ),
                    Subject = table.Column<string>(
                        type: "character varying(300)",
                        maxLength: 300,
                        nullable: false
                    ),
                    HtmlBody = table.Column<string>(
                        type: "character varying(50000)",
                        maxLength: 50000,
                        nullable: false
                    ),
                    PlainTextBody = table.Column<string>(
                        type: "character varying(20000)",
                        maxLength: 20000,
                        nullable: false
                    ),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    MaxAttempts = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    LastAttemptAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    SentAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    LeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    LockedUntil = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    LockedBy = table.Column<string>(
                        type: "character varying(128)",
                        maxLength: 128,
                        nullable: true
                    ),
                    LastError = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
                        nullable: true
                    ),
                    LastErrorCode = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    SkipReason = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    ManualRetryCount = table.Column<int>(
                        type: "integer",
                        nullable: false,
                        defaultValue: 0
                    ),
                    LastManualRetryAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    LastManualRetryActor = table.Column<string>(type: "jsonb", nullable: true),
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
                    table.PrimaryKey("PK_email_outbox_messages", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "notifications",
                schema: "notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Content = table.Column<string>(type: "jsonb", nullable: false),
                    Severity = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    Action = table.Column<string>(type: "jsonb", nullable: true),
                    Type = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false,
                        defaultValue: "General"
                    ),
                    Priority = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false,
                        defaultValue: "Normal"
                    ),
                    Category = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: true
                    ),
                    Title = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    Actor = table.Column<string>(type: "jsonb", nullable: true),
                    IsRead = table.Column<bool>(
                        type: "boolean",
                        nullable: false,
                        defaultValue: false
                    ),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP"
                    ),
                    ExpiresAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "push_subscriptions",
                schema: "notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Endpoint = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    P256dh = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    Auth = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP"
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_push_subscriptions", x => x.Id);
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_outbox_messages_BranchId_NextAttemptAt_CreatedAt",
                schema: "email_delivery",
                table: "email_outbox_messages",
                columns: new[] { "BranchId", "NextAttemptAt", "CreatedAt" },
                filter: "\"IsActive\" = TRUE AND \"BranchId\" IS NOT NULL AND \"Status\" IN ('Pending', 'RetryScheduled')"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_outbox_messages_BranchId_Status_CreatedAt",
                schema: "email_delivery",
                table: "email_outbox_messages",
                columns: new[] { "BranchId", "Status", "CreatedAt" },
                filter: "\"IsActive\" = TRUE AND \"BranchId\" IS NOT NULL"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_outbox_messages_DeduplicationKey",
                schema: "email_delivery",
                table: "email_outbox_messages",
                column: "DeduplicationKey",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_outbox_messages_IsActive",
                schema: "email_delivery",
                table: "email_outbox_messages",
                column: "IsActive"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_outbox_messages_LockedUntil_CreatedAt",
                schema: "email_delivery",
                table: "email_outbox_messages",
                columns: new[] { "LockedUntil", "CreatedAt" },
                filter: "\"IsActive\" = TRUE AND \"Status\" = 'Sending'"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_outbox_messages_NextAttemptAt_CreatedAt",
                schema: "email_delivery",
                table: "email_outbox_messages",
                columns: new[] { "NextAttemptAt", "CreatedAt" },
                filter: "\"IsActive\" = TRUE AND \"Status\" IN ('Pending', 'RetryScheduled')"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_outbox_messages_Status_NextAttemptAt_CreatedAt",
                schema: "email_delivery",
                table: "email_outbox_messages",
                columns: new[] { "Status", "NextAttemptAt", "CreatedAt" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_notifications_AccountId_CreatedAt",
                schema: "notifications",
                table: "notifications",
                columns: new[] { "AccountId", "CreatedAt" },
                descending: new[] { false, true }
            );

            migrationBuilder.CreateIndex(
                name: "IX_notifications_AccountId_IsRead",
                schema: "notifications",
                table: "notifications",
                columns: new[] { "AccountId", "IsRead" },
                filter: "\"IsRead\" = false"
            );

            migrationBuilder.CreateIndex(
                name: "IX_push_subscriptions_AccountId",
                schema: "notifications",
                table: "push_subscriptions",
                column: "AccountId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_push_subscriptions_Endpoint",
                schema: "notifications",
                table: "push_subscriptions",
                column: "Endpoint",
                unique: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "email_outbox_messages", schema: "email_delivery");

            migrationBuilder.DropTable(name: "notifications", schema: "notifications");

            migrationBuilder.DropTable(name: "push_subscriptions", schema: "notifications");
        }
    }
}
