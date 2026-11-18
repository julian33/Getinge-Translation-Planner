using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Getinge_Translation_Planner.Migrations
{
    /// <inheritdoc />
    public partial class AddTranslationItemFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ExternalFileId",
                table: "TranslationTask",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FileName",
                table: "TranslationItem",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "TranslationItemFile",
                columns: table => new
                {
                    ItemId = table.Column<int>(type: "integer", nullable: false),
                    FileContent = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TranslationItemFile", x => x.ItemId);
                    table.ForeignKey(
                        name: "FK_TranslationItemFile_TranslationItem_ItemId",
                        column: x => x.ItemId,
                        principalTable: "TranslationItem",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TranslationItemFile");

            migrationBuilder.DropColumn(
                name: "ExternalFileId",
                table: "TranslationTask");

            migrationBuilder.DropColumn(
                name: "FileName",
                table: "TranslationItem");
        }
    }
}
