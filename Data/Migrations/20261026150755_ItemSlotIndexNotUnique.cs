using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurvivalsJourneyServer.Data.Migrations
{
    /// <inheritdoc />
    public partial class ItemSlotIndexNotUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Items_OwnerId_Container_Slot",
                table: "Items");

            migrationBuilder.CreateIndex(
                name: "IX_Items_OwnerId_Container_Slot",
                table: "Items",
                columns: new[] { "OwnerId", "Container", "Slot" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Items_OwnerId_Container_Slot",
                table: "Items");

            migrationBuilder.CreateIndex(
                name: "IX_Items_OwnerId_Container_Slot",
                table: "Items",
                columns: new[] { "OwnerId", "Container", "Slot" },
                unique: true);
        }
    }
}
