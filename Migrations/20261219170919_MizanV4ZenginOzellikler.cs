using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class MizanV4ZenginOzellikler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Ikon",
                table: "Kategoriler",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Renk",
                table: "Kategoriler",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ikon",
                table: "Harcamalar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NotKaydiId",
                table: "Gorevler",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AltGorevler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TamamlandiMi = table.Column<bool>(type: "bit", nullable: false),
                    Sira = table.Column<int>(type: "int", nullable: false),
                    GorevId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AltGorevler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AltGorevler_Gorevler_GorevId",
                        column: x => x.GorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Mesaj = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Tur = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OkunduMu = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IlgiliUrl = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bildirimler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "YerImleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Ikon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Sira = table.Column<int>(type: "int", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YerImleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YerImleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "AltGorevler",
                columns: new[] { "Id", "Baslik", "GorevId", "Sira", "TamamlandiMi" },
                values: new object[,]
                {
                    { 1, "Mimari diyagramı slayt 3'e ekle", 1, 1, true },
                    { 2, "Canlı demo akışını 1 kez prova et", 1, 2, false },
                    { 3, "Sonuç ve soru-cevap slaytını düzenle", 1, 3, false },
                    { 4, "EF Core migration komutlarını özetle", 2, 1, true },
                    { 5, "SQL Server yedekleme adımlarını not al", 2, 2, false }
                });

            migrationBuilder.InsertData(
                table: "Bildirimler",
                columns: new[] { "Id", "Baslik", "IlgiliUrl", "KullaniciId", "Mesaj", "OkunduMu", "OlusturmaTarihi", "Tur" },
                values: new object[,]
                {
                    { 1, "Mizan Bildirim Merkezi Hazır", "/Ajanda/Index", 1, "Görev hatırlatmaları, bütçe uyarıları ve yaklaşan sabit ödemelerin burada görünecek.", false, new DateTime(2026, 12, 19, 9, 0, 0, 0, DateTimeKind.Unspecified), "Sistem" },
                    { 2, "Mizan'a Hoş Geldin", "/Ajanda/Index", 2, "Bildirim zilinden hatırlatmalarını ve odak uyarılarını takip edebilirsin.", false, new DateTime(2026, 12, 19, 9, 0, 0, 0, DateTimeKind.Unspecified), "Sistem" }
                });

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 1,
                column: "NotKaydiId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 2,
                column: "NotKaydiId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 3,
                column: "NotKaydiId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 4,
                column: "NotKaydiId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Gorevler",
                keyColumn: "Id",
                keyValue: 5,
                column: "NotKaydiId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 2,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 3,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 4,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 5,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 101,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 102,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 103,
                column: "Ikon",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "📚", "#60a5fa" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "💡", "#fbbf24" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "🌿", "#34d399" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "🎓", "#60a5fa" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "🌿", "#34d399" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "💻", "#a78bfa" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "☕", "#fbbf24" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "🚌", "#60a5fa" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "📚", "#a78bfa" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "🏷️", "#94a3b8" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 101,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "🎓", "#34d399" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 102,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "💰", "#34d399" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 103,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "💼", "#38bdf8" });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 104,
                columns: new[] { "Ikon", "Renk" },
                values: new object[] { "🎁", "#fbbf24" });

            migrationBuilder.InsertData(
                table: "YerImleri",
                columns: new[] { "Id", "Baslik", "Durum", "Ikon", "KullaniciId", "Sira", "Url" },
                values: new object[,]
                {
                    { 1, "GitHub", 1, "💻", 1, 1, "https://github.com" },
                    { 2, "Ders Notları", 1, "📚", 1, 2, "/Not/Index" },
                    { 3, "Takvim", 1, "🎓", 1, 3, "/Takvim/Index" },
                    { 4, "GitHub", 1, "💻", 2, 1, "https://github.com" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_NotKaydiId",
                table: "Gorevler",
                column: "NotKaydiId");

            migrationBuilder.CreateIndex(
                name: "IX_AltGorevler_GorevId",
                table: "AltGorevler",
                column: "GorevId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_KullaniciId",
                table: "Bildirimler",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_YerImleri_KullaniciId",
                table: "YerImleri",
                column: "KullaniciId");

            migrationBuilder.AddForeignKey(
                name: "FK_Gorevler_Notlar_NotKaydiId",
                table: "Gorevler",
                column: "NotKaydiId",
                principalTable: "Notlar",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Gorevler_Notlar_NotKaydiId",
                table: "Gorevler");

            migrationBuilder.DropTable(
                name: "AltGorevler");

            migrationBuilder.DropTable(
                name: "Bildirimler");

            migrationBuilder.DropTable(
                name: "YerImleri");

            migrationBuilder.DropIndex(
                name: "IX_Gorevler_NotKaydiId",
                table: "Gorevler");

            migrationBuilder.DropColumn(
                name: "Ikon",
                table: "Kategoriler");

            migrationBuilder.DropColumn(
                name: "Renk",
                table: "Kategoriler");

            migrationBuilder.DropColumn(
                name: "Ikon",
                table: "Harcamalar");

            migrationBuilder.DropColumn(
                name: "NotKaydiId",
                table: "Gorevler");
        }
    }
}
