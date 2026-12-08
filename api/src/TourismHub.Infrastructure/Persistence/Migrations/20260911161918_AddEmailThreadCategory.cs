using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailThreadCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                schema: "correspondence",
                table: "email_threads",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Primary"
            );

            migrationBuilder.CreateIndex(
                name: "IX_email_threads_MailboxAccountId_Category_LastMessageAt",
                schema: "correspondence",
                table: "email_threads",
                columns: new[] { "MailboxAccountId", "Category", "LastMessageAt" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_email_threads_MailboxAccountId_Category_LastMessageAt",
                schema: "correspondence",
                table: "email_threads"
            );

            migrationBuilder.DropColumn(
                name: "Category",
                schema: "correspondence",
                table: "email_threads"
            );
        }
    }
}
