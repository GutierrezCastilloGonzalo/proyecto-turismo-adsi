using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailMessageReferencesAndDropThreadParticipantUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_email_threads_MailboxAccountId_ParticipantEmail",
                schema: "correspondence",
                table: "email_threads"
            );

            migrationBuilder.AddColumn<string>(
                name: "References",
                schema: "correspondence",
                table: "email_messages",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_threads_MailboxAccountId_ParticipantEmail",
                schema: "correspondence",
                table: "email_threads",
                columns: new[] { "MailboxAccountId", "ParticipantEmail" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_email_threads_MailboxAccountId_ParticipantEmail",
                schema: "correspondence",
                table: "email_threads"
            );

            migrationBuilder.DropColumn(
                name: "References",
                schema: "correspondence",
                table: "email_messages"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_threads_MailboxAccountId_ParticipantEmail",
                schema: "correspondence",
                table: "email_threads",
                columns: new[] { "MailboxAccountId", "ParticipantEmail" },
                unique: true,
                filter: "\"IsActive\" = TRUE"
            );
        }
    }
}
