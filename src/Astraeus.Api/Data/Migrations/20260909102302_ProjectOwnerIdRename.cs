using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Astraeus.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProjectOwnerIdRename : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OwnerId",
                table: "Projects",
                newName: "OwnerIdOld");

            migrationBuilder.RenameIndex(
                name: "IX_Projects_OwnerId_Name",
                table: "Projects",
                newName: "IX_Projects_OwnerIdOld_Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OwnerIdOld",
                table: "Projects",
                newName: "OwnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Projects_OwnerIdOld_Name",
                table: "Projects",
                newName: "IX_Projects_OwnerId_Name");
        }
    }
}
