using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Astraeus.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ContainerOrchistrationVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OrchistrationVersion",
                table: "Containers",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OrchistrationVersion",
                table: "Containers");
        }
    }
}
