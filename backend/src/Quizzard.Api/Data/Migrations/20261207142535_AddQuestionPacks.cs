using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quizzard.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionPacks : Migration
    {
        /// <inheritdoc />
        // Elle düzenlendi (data migration). EF'in ürettiği hali pack_id'yi mevcut satırlara
        // 00000000-... değeriyle ekliyordu; dolu bir veritabanında yabancı anahtar adımı patlardı.
        // Bunun yerine: paketsiz sorular varsa onları "Karışık" paketine taşıyoruz.
        // Paket kimliği QuestionSeed.MixedPackId ile aynı, ama bilinçli olarak sabit yazıldı:
        // migration'lar uygulama koduna bağımlı olmamalı (kod değişir, migration değişmez).
        private const string MixedPackId = "8f1c2a4e-0000-4c1a-9d3e-000000000001";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "question_packs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_question_packs", x => x.id);
                });

            // 1) Önce kolonu boş bırakılabilir ekle; mevcut satırlar NULL olur.
            migrationBuilder.AddColumn<Guid>(
                name: "pack_id",
                table: "questions",
                type: "uuid",
                nullable: true);

            // 2) Paketsiz soru varsa "Karışık" paketini oluştur ve hepsini ona bağla.
            //    Boş veritabanında (yeni kurulum, testler) hiçbir şey yapmaz; orada paketi seed ekler.
            migrationBuilder.Sql($"""
                INSERT INTO question_packs (id, title, description, created_at)
                SELECT '{MixedPackId}', 'Karışık', 'Her konudan biraz: bilim, tarih, yazılım ve daha fazlası.', now()
                WHERE EXISTS (SELECT 1 FROM questions);

                UPDATE questions SET pack_id = '{MixedPackId}' WHERE pack_id IS NULL;
                """);

            // 3) Artık her sorunun paketi var: kolonu zorunlu yap.
            migrationBuilder.AlterColumn<Guid>(
                name: "pack_id",
                table: "questions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_questions_pack_id",
                table: "questions",
                column: "pack_id");

            migrationBuilder.AddForeignKey(
                name: "fk_questions_question_packs_pack_id",
                table: "questions",
                column: "pack_id",
                principalTable: "question_packs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_questions_question_packs_pack_id",
                table: "questions");

            migrationBuilder.DropTable(
                name: "question_packs");

            migrationBuilder.DropIndex(
                name: "ix_questions_pack_id",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "pack_id",
                table: "questions");
        }
    }
}
