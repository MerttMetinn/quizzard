using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quizzard.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_questions_pack_id",
                table: "questions");

            migrationBuilder.AddColumn<int>(
                name: "position",
                table: "questions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Elle eklendi: mevcut sorular her paket içinde 0, 1, 2… diye sıralanır (hepsi 0 kalmasın).
            migrationBuilder.Sql("""
                UPDATE questions AS q
                SET position = numbered.row_number - 1
                FROM (
                    SELECT id, row_number() OVER (PARTITION BY pack_id ORDER BY id) AS row_number
                    FROM questions
                ) AS numbered
                WHERE q.id = numbered.id;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_questions_pack_id_position",
                table: "questions",
                columns: new[] { "pack_id", "position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_questions_pack_id_position",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "position",
                table: "questions");

            migrationBuilder.CreateIndex(
                name: "ix_questions_pack_id",
                table: "questions",
                column: "pack_id");
        }
    }
}
