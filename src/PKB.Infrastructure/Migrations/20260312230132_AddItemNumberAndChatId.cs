using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PKB.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddItemNumberAndChatId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ItemNumber",
                table: "KnowledgeItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "TelegramChatId",
                table: "KnowledgeItems",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeItems_UserId_ItemNumber",
                table: "KnowledgeItems",
                columns: new[] { "UserId", "ItemNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_KnowledgeItems_UserId_ItemNumber",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "ItemNumber",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "TelegramChatId",
                table: "KnowledgeItems");
        }
    }
}
