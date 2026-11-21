using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Getinge_Translation_Planner.Migrations
{
    /// <inheritdoc />
    public partial class AddWeeklyQuota : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ExternalFileId",
                table: "TranslationTask",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "QuotaSettings",
                columns: table => new
                {
                    QuotaSettingId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DefaultMaxWords = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotaSettings", x => x.QuotaSettingId);
                });

            migrationBuilder.CreateTable(
                name: "WeeklyQuotas",
                columns: table => new
                {
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    MaxWords = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklyQuotas", x => x.WeekStart);
                });

            migrationBuilder.InsertData(
                table: "QuotaSettings",
                columns: new[] { "QuotaSettingId", "DefaultMaxWords" },
                values: new object[] { 1, 10000 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuotaSettings");

            migrationBuilder.DropTable(
                name: "WeeklyQuotas");

            migrationBuilder.DropColumn(
                name: "ExternalFileId",
                table: "TranslationTask");
        }
    }
}
