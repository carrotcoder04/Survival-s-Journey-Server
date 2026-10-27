using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurvivalsJourneyServer.Migrations
{
    /// <inheritdoc />
    public partial class Shop : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "AllowedClasses",
                table: "ItemTemplates",
                type: "tinyint unsigned",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<byte>(
                name: "Rarity",
                table: "ItemTemplates",
                type: "tinyint unsigned",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<int>(
                name: "RequiredLevel",
                table: "ItemTemplates",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "SellPrice",
                table: "ItemTemplates",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Gem",
                table: "Characters",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "ShopPurchases",
                columns: table => new
                {
                    CharacterId = table.Column<int>(type: "int", nullable: false),
                    EntryId = table.Column<ushort>(type: "smallint unsigned", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false),
                    Period = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShopPurchases", x => new { x.CharacterId, x.EntryId });
                    table.ForeignKey(
                        name: "FK_ShopPurchases_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShopPurchases");

            migrationBuilder.DropColumn(
                name: "AllowedClasses",
                table: "ItemTemplates");

            migrationBuilder.DropColumn(
                name: "Rarity",
                table: "ItemTemplates");

            migrationBuilder.DropColumn(
                name: "RequiredLevel",
                table: "ItemTemplates");

            migrationBuilder.DropColumn(
                name: "SellPrice",
                table: "ItemTemplates");

            migrationBuilder.DropColumn(
                name: "Gem",
                table: "Characters");
        }
    }
}
