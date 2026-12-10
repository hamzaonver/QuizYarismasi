using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuizArena.Data.Migrations
{
    /// <inheritdoc />
    public partial class V12_Cesitlilik : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // v1.2: yeni soru türleri (3 bilgi kartı, 4 yazılı cevap), soru resmi, yazılı cevap metni ve takım modu.
            // Hepsi boş/0 varsayılanla ekleniyor; eski veriler aynen kalıyor.
            migrationBuilder.DropCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions");

            migrationBuilder.AddColumn<int>(
                name: "TeamCount",
                table: "QuizSessions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ImagePath",
                table: "Questions",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeamNo",
                table: "Participants",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AnswerText",
                table: "ParticipantAnswers",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuizSessions_TeamCount",
                table: "QuizSessions",
                sql: "\"TeamCount\" = 0 OR \"TeamCount\" BETWEEN 2 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions",
                sql: "\"Type\" IN (0, 1, 2, 3, 4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Participants_TeamNo",
                table: "Participants",
                sql: "\"TeamNo\" IS NULL OR \"TeamNo\" BETWEEN 1 AND 4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_QuizSessions_TeamCount",
                table: "QuizSessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Participants_TeamNo",
                table: "Participants");

            migrationBuilder.DropColumn(
                name: "TeamCount",
                table: "QuizSessions");

            migrationBuilder.DropColumn(
                name: "ImagePath",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "TeamNo",
                table: "Participants");

            migrationBuilder.DropColumn(
                name: "AnswerText",
                table: "ParticipantAnswers");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions",
                sql: "\"Type\" IN (0, 1, 2)");
        }
    }
}
