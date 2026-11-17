using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Astraeus.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ContainerVolumeSize : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "VolumeSizeMb",
                table: "Containers",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VolumeSizeMb",
                table: "Containers");
        }
    }
}
