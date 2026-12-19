using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class MizanV2Ozellikler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KapakResmiYolu",
                table: "Notlar",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Kullanicilar",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "HatirlatmaZamani",
                table: "Gorevler",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MailGonderildiMi",
                table: "Gorevler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Aliskanliklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Ikon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    HedefGunSayisi = table.Column<int>(type: "int", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Aliskanliklar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Aliskanliklar_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NotGorselleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotKaydiId = table.Column<int>(type: "int", nullable: false),
                    DosyaYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    YuklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotGorselleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotGorselleri_Notlar_NotKaydiId",
                        column: x => x.NotKaydiId,
                        principalTable: "Notlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OdakOturumlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Mod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SureDakika = table.Column<int>(type: "int", nullable: false),
                    BaslangicZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BitisZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GorevId = table.Column<int>(type: "int", nullable: true),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdakOturumlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OdakOturumlari_Gorevler_GorevId",
                        column: x => x.GorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OdakOturumlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AliskanlikKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AliskanlikId = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TamamlandiMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AliskanlikKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AliskanlikKayitlari_Aliskanliklar_AliskanlikId",
                        column: x => x.AliskanlikId,
                        principalTable: "Aliskanliklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Aliskanliklar",
                columns: new[] { "Id", "Ad", "Durum", "HedefGunSayisi", "Ikon", "KullaniciId" },
                values: new object[,]
                {
                    { 1, "2L Su İç", 1, 30, "💧", 1 },
                    { 2, "20 dk Kitap Oku", 1, 21, "📖", 1 },
                    { 3, "Derin Çalışma", 1, 30, "🎯", 1 },
                    { 4, "Sabah Yürüyüşü", 1, 21, "🚶", 2 },
                    { 5, "30 dk Kod Pratiği", 1, 30, "⌨️", 2 }
                });

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "HatirlatmaZamani", "MailGonderildiMi" },
                values: new object[] { null, false });

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "HatirlatmaZamani", "MailGonderildiMi" },
                values: new object[] { null, false });

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "HatirlatmaZamani", "MailGonderildiMi" },
                values: new object[] { null, false });

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "HatirlatmaZamani", "MailGonderildiMi" },
                values: new object[] { null, false });

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "HatirlatmaZamani", "MailGonderildiMi" },
                values: new object[] { null, false });

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 1,
                column: "Email",
                value: "admin@mizan.local");

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 2,
                column: "Email",
                value: "ahmet@mizan.local");

            migrationBuilder.UpdateData(
                table: "Notlar",
                keyColumn: "Id",
                keyValue: 1,
                column: "KapakResmiYolu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Notlar",
                keyColumn: "Id",
                keyValue: 2,
                column: "KapakResmiYolu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Notlar",
                keyColumn: "Id",
                keyValue: 3,
                column: "KapakResmiYolu",
                value: null);

            migrationBuilder.InsertData(
                table: "OdakOturumlari",
                columns: new[] { "Id", "BaslangicZamani", "BitisZamani", "GorevId", "KullaniciId", "Mod", "SureDakika" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 19, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 19, 10, 25, 0, 0, DateTimeKind.Unspecified), 1, 1, "Pomodoro", 25 },
                    { 2, new DateTime(2026, 12, 18, 11, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 18, 11, 45, 0, 0, DateTimeKind.Unspecified), 2, 1, "GeriSayim", 45 },
                    { 3, new DateTime(2026, 12, 19, 11, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 19, 11, 25, 0, 0, DateTimeKind.Unspecified), 4, 2, "Pomodoro", 25 }
                });

            migrationBuilder.InsertData(
                table: "AliskanlikKayitlari",
                columns: new[] { "Id", "AliskanlikId", "TamamlandiMi", "Tarih" },
                values: new object[,]
                {
                    { 1, 1, true, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, 1, true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, 1, true, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 4, 1, true, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 5, 2, true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 6, 2, true, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 7, 3, true, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 8, 4, true, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 9, 5, true, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AliskanlikKayitlari_AliskanlikId_Tarih",
                table: "AliskanlikKayitlari",
                columns: new[] { "AliskanlikId", "Tarih" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Aliskanliklar_KullaniciId",
                table: "Aliskanliklar",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_NotGorselleri_NotKaydiId",
                table: "NotGorselleri",
                column: "NotKaydiId");

            migrationBuilder.CreateIndex(
                name: "IX_OdakOturumlari_GorevId",
                table: "OdakOturumlari",
                column: "GorevId");

            migrationBuilder.CreateIndex(
                name: "IX_OdakOturumlari_KullaniciId",
                table: "OdakOturumlari",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AliskanlikKayitlari");

            migrationBuilder.DropTable(
                name: "NotGorselleri");

            migrationBuilder.DropTable(
                name: "OdakOturumlari");

            migrationBuilder.DropTable(
                name: "Aliskanliklar");

            migrationBuilder.DropColumn(
                name: "KapakResmiYolu",
                table: "Notlar");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "HatirlatmaZamani",
                table: "Gorevler");

            migrationBuilder.DropColumn(
                name: "MailGonderildiMi",
                table: "Gorevler");
        }
    }
}
