using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurvivalsJourneyServer.Migrations
{
    /// <inheritdoc />
    public partial class M005 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<float>(
                name: "DodgeRate",
                table: "Stats",
                type: "float",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<float>(
                name: "HealthRegen",
                table: "Stats",
                type: "float",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<float>(
                name: "LifeSteal",
                table: "Stats",
                type: "float",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<float>(
                name: "ManaRegen",
                table: "Stats",
                type: "float",
                nullable: false,
                // Nhân vật đã có trước đây hồi mana theo mặc định bên client (4/giây).
                defaultValue: 4f);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DodgeRate",
                table: "Stats");

            migrationBuilder.DropColumn(
                name: "HealthRegen",
                table: "Stats");

            migrationBuilder.DropColumn(
                name: "LifeSteal",
                table: "Stats");

            migrationBuilder.DropColumn(
                name: "ManaRegen",
                table: "Stats");
        }
    }
}
