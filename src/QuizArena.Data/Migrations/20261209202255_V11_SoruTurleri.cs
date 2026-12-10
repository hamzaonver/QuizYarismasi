using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuizArena.Data.Migrations
{
    /// <inheritdoc />
    public partial class V11_SoruTurleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // v1.1: Soru türü sütunu. Eski soruların hepsi 0 (çoktan seçmeli) olur, hiçbir veri bozulmaz.
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Questions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions",
                sql: "\"Type\" IN (0, 1, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Questions");
        }
    }
}
