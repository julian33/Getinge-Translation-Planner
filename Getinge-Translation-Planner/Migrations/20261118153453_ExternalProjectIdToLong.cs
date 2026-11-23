using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Getinge_Translation_Planner.Migrations
{
    /// <inheritdoc />
    public partial class ExternalProjectIdToLong : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "ExternalProjectId",
                table: "TranslationTask",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ExternalProjectId",
                table: "TranslationItem",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExternalProjectId",
                table: "TranslationItem");

            migrationBuilder.AlterColumn<int>(
                name: "ExternalProjectId",
                table: "TranslationTask",
                type: "integer",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);
        }
    }
}
