using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Astraeus.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProjectOwnerEntityRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Users_UserEntityId",
                table: "Projects");

            migrationBuilder.RenameColumn(
                name: "UserEntityId",
                table: "Projects",
                newName: "OwnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Projects_UserEntityId",
                table: "Projects",
                newName: "IX_Projects_OwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Users_OwnerId",
                table: "Projects",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

                //
                // --- DATA MIGRATION ---
                //

                // 1. Insert new users for all distinct OwnerIdOld values
                migrationBuilder.Sql(@"
                    INSERT INTO ""Users"" (""Id"", ""ExternalId"", ""DisplayName"", ""Email"", ""CreatedAt"", ""UpdatedAt"")
                    SELECT gen_random_uuid(), p.""OwnerIdOld"", NULL, NULL, NOW(), NOW()
                    FROM ""Projects"" p
                    WHERE p.""OwnerIdOld"" IS NOT NULL
                      AND NOT EXISTS (
                            SELECT 1 FROM ""Users"" u WHERE u.""ExternalId"" = p.""OwnerIdOld""
                      );
                ");

                // 2. Update Project.OwnerId to match the newly created User.Id
                migrationBuilder.Sql(@"
                    UPDATE ""Projects"" p
                    SET ""OwnerId"" = u.""Id""
                    FROM ""Users"" u
                    WHERE p.""OwnerIdOld"" = u.""ExternalId"";
                ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Users_OwnerId",
                table: "Projects");

            migrationBuilder.RenameColumn(
                name: "OwnerId",
                table: "Projects",
                newName: "UserEntityId");

            migrationBuilder.RenameIndex(
                name: "IX_Projects_OwnerId",
                table: "Projects",
                newName: "IX_Projects_UserEntityId");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Users_UserEntityId",
                table: "Projects",
                column: "UserEntityId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
