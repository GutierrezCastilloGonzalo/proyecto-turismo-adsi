using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "auth");

            migrationBuilder.RenameTable(name: "sessions", newName: "sessions", newSchema: "auth");

            migrationBuilder.RenameTable(name: "roles", newName: "roles", newSchema: "auth");

            migrationBuilder.RenameTable(
                name: "role_permissions",
                newName: "role_permissions",
                newSchema: "auth"
            );

            migrationBuilder.RenameTable(
                name: "api_tokens",
                newName: "api_tokens",
                newSchema: "auth"
            );

            migrationBuilder.RenameTable(name: "accounts", newName: "accounts", newSchema: "auth");

            migrationBuilder.RenameTable(
                name: "account_roles",
                newName: "account_roles",
                newSchema: "auth"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(name: "sessions", schema: "auth", newName: "sessions");

            migrationBuilder.RenameTable(name: "roles", schema: "auth", newName: "roles");

            migrationBuilder.RenameTable(
                name: "role_permissions",
                schema: "auth",
                newName: "role_permissions"
            );

            migrationBuilder.RenameTable(name: "api_tokens", schema: "auth", newName: "api_tokens");

            migrationBuilder.RenameTable(name: "accounts", schema: "auth", newName: "accounts");

            migrationBuilder.RenameTable(
                name: "account_roles",
                schema: "auth",
                newName: "account_roles"
            );
        }
    }
}
