using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PKB.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase1Foundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_KnowledgeItems_UserId_Status",
                table: "KnowledgeItems");

            migrationBuilder.AddColumn<bool>(
                name: "IsAuto",
                table: "Tags",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "KnowledgeItems",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FilePath",
                table: "KnowledgeItems",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FileSizeBytes",
                table: "KnowledgeItems",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "IsImportant",
                table: "KnowledgeItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ProcessingStatus",
                table: "KnowledgeItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "SourceChatId",
                table: "KnowledgeItems",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceChatTitle",
                table: "KnowledgeItems",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Summary",
                table: "KnowledgeItems",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "UserSettings",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefaultTtlDays = table.Column<int>(type: "integer", nullable: false, defaultValue: 90),
                    DigestEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    DigestDay = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    DigestHour = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)10),
                    Timezone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, defaultValue: "Europe/Kiev")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserSettings_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeItems_UserId_SourceChatId",
                table: "KnowledgeItems",
                columns: new[] { "UserId", "SourceChatId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeItems_UserId_Status",
                table: "KnowledgeItems",
                columns: new[] { "UserId", "Status" },
                filter: "\"DeletedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSettings");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeItems_UserId_SourceChatId",
                table: "KnowledgeItems");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeItems_UserId_Status",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "IsAuto",
                table: "Tags");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "FilePath",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "FileSizeBytes",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "IsImportant",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "ProcessingStatus",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "SourceChatId",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "SourceChatTitle",
                table: "KnowledgeItems");

            migrationBuilder.DropColumn(
                name: "Summary",
                table: "KnowledgeItems");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeItems_UserId_Status",
                table: "KnowledgeItems",
                columns: new[] { "UserId", "Status" });
        }
    }
}
