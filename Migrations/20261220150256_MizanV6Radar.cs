using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class MizanV6Radar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RadarBultenSaati",
                table: "Kullanicilar",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "08:30");

            migrationBuilder.AddColumn<bool>(
                name: "RadarGlobalKaynakAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "RadarKritikEsik",
                table: "Kullanicilar",
                type: "int",
                nullable: false,
                defaultValue: 8);

            migrationBuilder.AddColumn<bool>(
                name: "RadarKritikMailAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "RadarMailAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SonRadarBultenTarihi",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SonRadarTaramaTarihi",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "IlgiAlanlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AnahtarKelimeler = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Ikon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DilTercihi = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IlgiAlanlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IlgiAlanlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RadarOgeleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Ozet = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NedenOnemli = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Link = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    LinkHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Kaynak = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Kategori = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IlgiAlaniId = table.Column<int>(type: "int", nullable: true),
                    OnemPuani = table.Column<int>(type: "int", nullable: false),
                    YayinTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SonTarihTahmini = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnalizKaynagi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OkunduMu = table.Column<bool>(type: "bit", nullable: false),
                    KaydedildiMi = table.Column<bool>(type: "bit", nullable: false),
                    MailGonderildiMi = table.Column<bool>(type: "bit", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadarOgeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RadarOgeleri_IlgiAlanlari_IlgiAlaniId",
                        column: x => x.IlgiAlaniId,
                        principalTable: "IlgiAlanlari",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RadarOgeleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "IlgiAlanlari",
                columns: new[] { "Id", "Ad", "AnahtarKelimeler", "DilTercihi", "Durum", "Ikon", "KullaniciId" },
                values: new object[,]
                {
                    { 1, "Yapay Zeka", "yapay zeka, LLM, AI, Gemini, makine öğrenmesi", "TR+EN", 1, "🤖", 1 },
                    { 2, "Yazılım & .NET", ".NET, C#, ASP.NET Core, yazılım geliştirme, GitHub", "TR+EN", 1, "💻", 1 },
                    { 3, "Finans & Ekonomi", "ekonomi, faiz, merkez bankası, borsa, enflasyon", "TR", 1, "💹", 1 },
                    { 4, "Dünya Gündemi", "dünya gündemi, küresel ekonomi, teknoloji haberleri", "TR+EN", 1, "🌍", 1 },
                    { 5, "Sertifika & Bootcamp", "ücretsiz sertifika, bootcamp, burs, free certification, scholarship", "TR+EN", 1, "🎓", 1 },
                    { 6, "Yapay Zeka", "yapay zeka, LLM, AI, Gemini, makine öğrenmesi", "TR+EN", 1, "🤖", 2 },
                    { 7, "Yazılım & .NET", ".NET, C#, ASP.NET Core, yazılım geliştirme, GitHub", "TR+EN", 1, "💻", 2 },
                    { 8, "Finans & Ekonomi", "ekonomi, faiz, merkez bankası, borsa, enflasyon", "TR", 1, "💹", 2 },
                    { 9, "Dünya Gündemi", "dünya gündemi, küresel ekonomi, teknoloji haberleri", "TR+EN", 1, "🌍", 2 },
                    { 10, "Sertifika & Bootcamp", "ücretsiz sertifika, bootcamp, burs, free certification, scholarship", "TR+EN", 1, "🎓", 2 }
                });

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "RadarBultenSaati", "RadarGlobalKaynakAktif", "RadarKritikEsik", "RadarKritikMailAktif", "RadarMailAktif", "SonRadarBultenTarihi", "SonRadarTaramaTarihi" },
                values: new object[] { "08:30", true, 8, true, true, null, null });

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "RadarBultenSaati", "RadarGlobalKaynakAktif", "RadarKritikEsik", "RadarKritikMailAktif", "RadarMailAktif", "SonRadarBultenTarihi", "SonRadarTaramaTarihi" },
                values: new object[] { "08:30", true, 8, true, true, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_IlgiAlanlari_KullaniciId",
                table: "IlgiAlanlari",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_RadarOgeleri_IlgiAlaniId",
                table: "RadarOgeleri",
                column: "IlgiAlaniId");

            migrationBuilder.CreateIndex(
                name: "IX_RadarOgeleri_KullaniciId_LinkHash",
                table: "RadarOgeleri",
                columns: new[] { "KullaniciId", "LinkHash" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RadarOgeleri");

            migrationBuilder.DropTable(
                name: "IlgiAlanlari");

            migrationBuilder.DropColumn(
                name: "RadarBultenSaati",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarGlobalKaynakAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarKritikEsik",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarKritikMailAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarMailAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "SonRadarBultenTarihi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "SonRadarTaramaTarihi",
                table: "Kullanicilar");
        }
    }
}
