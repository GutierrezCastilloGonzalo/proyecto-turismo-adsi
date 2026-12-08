using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UniqueAccountPersonId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_accounts_PersonId",
                schema: "auth",
                table: "accounts"
            );

            migrationBuilder.CreateIndex(
                name: "IX_accounts_PersonId",
                schema: "auth",
                table: "accounts",
                column: "PersonId",
                unique: true,
                filter: "\"PersonId\" IS NOT NULL AND \"IsActive\" = TRUE"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_accounts_PersonId",
                schema: "auth",
                table: "accounts"
            );

            migrationBuilder.CreateIndex(
                name: "IX_accounts_PersonId",
                schema: "auth",
                table: "accounts",
                column: "PersonId"
            );
        }
    }
}
