using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Getinge_Translation_Planner.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalFileId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ExternalFileId",
                table: "TranslationTask",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExternalFileId",
                table: "TranslationTask");
        }
    }
}
