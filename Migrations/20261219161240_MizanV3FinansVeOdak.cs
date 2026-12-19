using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class MizanV3FinansVeOdak : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AylikButceLimiti",
                table: "Kategoriler",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IslemTuru",
                table: "Harcamalar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Gider");

            migrationBuilder.AddColumn<int>(
                name: "TekrarEdenIslemId",
                table: "Harcamalar",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FinansHedefleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    HedefTutar = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    BirikenTutar = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    HedefTarih = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinansHedefleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FinansHedefleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GelenKutusu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Icerik = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IslendiMi = table.Column<bool>(type: "bit", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GelenKutusu", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GelenKutusu_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GunSonuOzetleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Mod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GunSonuNotu = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ErtelenenGorevSayisi = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GunSonuOzetleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GunSonuOzetleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OnemliGunler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    HedefTarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SabitlendiMi = table.Column<bool>(type: "bit", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OnemliGunler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OnemliGunler_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TekrarEdenIslemler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Tutar = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IslemTuru = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Periyot = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IslemGunu = table.Column<int>(type: "int", nullable: false),
                    SonIslenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KategoriId = table.Column<int>(type: "int", nullable: true),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TekrarEdenIslemler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TekrarEdenIslemler_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_TekrarEdenIslemler_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "AjandaMesajlari",
                keyColumn: "Id",
                keyValue: 1,
                column: "Icerik",
                value: "Merhaba, ben Mizan. Aklındakileri tek satırda yazabilirsin: örneğin \"Kahve 140 TL, burs yattı 3000 TL, yarın sunumu bitir\".");

            migrationBuilder.UpdateData(
                table: "AjandaMesajlari",
                keyColumn: "Id",
                keyValue: 2,
                column: "Icerik",
                value: "Merhaba, ben Mizan. Gelir, gider, görev ya da gün içi odak desteğin için buradayım.");

            migrationBuilder.InsertData(
                table: "FinansHedefleri",
                columns: new[] { "Id", "Baslik", "BirikenTutar", "Durum", "HedefTarih", "HedefTutar", "KullaniciId" },
                values: new object[,]
                {
                    { 1, "Yeni Kulaklık", 1800m, 1, new DateTime(2027, 2, 2, 0, 0, 0, 0, DateTimeKind.Unspecified), 4500m, 1 },
                    { 2, "Acil Durum Fonu", 4200m, 1, new DateTime(2027, 4, 18, 0, 0, 0, 0, DateTimeKind.Unspecified), 10000m, 1 },
                    { 3, "Mekanik Klavye", 950m, 1, new DateTime(2027, 2, 17, 0, 0, 0, 0, DateTimeKind.Unspecified), 3200m, 2 }
                });

            migrationBuilder.InsertData(
                table: "GelenKutusu",
                columns: new[] { "Id", "Durum", "Icerik", "IslendiMi", "KullaniciId", "OlusturmaTarihi" },
                values: new object[,]
                {
                    { 1, 1, "Final projesi için veritabanı ER diyagramını temiz çiz", false, 1, new DateTime(2026, 12, 19, 7, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, 1, "Hafta sonu okunacak makale: Minimalist arayüzlerde tipografi", false, 1, new DateTime(2026, 12, 19, 8, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, 1, "Kütüphane kitap süresini uzat", false, 2, new DateTime(2026, 12, 19, 8, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "IslemTuru", "TekrarEdenIslemId" },
                values: new object[] { "Gider", null });

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "IslemTuru", "TekrarEdenIslemId" },
                values: new object[] { "Gider", null });

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "IslemTuru", "TekrarEdenIslemId" },
                values: new object[] { "Gider", null });

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "IslemTuru", "TekrarEdenIslemId" },
                values: new object[] { "Gider", null });

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "IslemTuru", "TekrarEdenIslemId" },
                values: new object[] { "Gider", null });

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 1,
                column: "AylikButceLimiti",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 2,
                column: "AylikButceLimiti",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 3,
                column: "AylikButceLimiti",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 4,
                column: "AylikButceLimiti",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 5,
                column: "AylikButceLimiti",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 6,
                column: "AylikButceLimiti",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 7,
                column: "AylikButceLimiti",
                value: 3000m);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 8,
                column: "AylikButceLimiti",
                value: 1200m);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 9,
                column: "AylikButceLimiti",
                value: 1500m);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 10,
                column: "AylikButceLimiti",
                value: 1000m);

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "AylikButceLimiti", "Durum", "KategoriAdi", "Tur" },
                values: new object[,]
                {
                    { 101, null, 1, "Burs", "Gelir" },
                    { 102, null, 1, "Maaş", "Gelir" },
                    { 103, null, 1, "Freelance", "Gelir" },
                    { 104, null, 1, "Harçlık", "Gelir" }
                });

            migrationBuilder.InsertData(
                table: "OnemliGunler",
                columns: new[] { "Id", "Aciklama", "Baslik", "Durum", "HedefTarih", "KullaniciId", "SabitlendiMi" },
                values: new object[,]
                {
                    { 1, "Final proje sunumu ve rapor teslimi", "Web Programlama Teslimi", 1, new DateTime(2026, 12, 31, 0, 0, 0, 0, DateTimeKind.Unspecified), 1, true },
                    { 2, "Sınav haftası başlangıcı", "Dönem Sonu Sınavları", 1, new DateTime(2027, 1, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), 1, true },
                    { 3, "CV ve portfolyo güncellemesi", "Staj Başvuru Son Günü", 1, new DateTime(2027, 1, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), 2, true }
                });

            migrationBuilder.InsertData(
                table: "TekrarEdenIslemler",
                columns: new[] { "Id", "AktifMi", "Baslik", "Durum", "IslemGunu", "IslemTuru", "KategoriId", "KullaniciId", "Periyot", "SonIslenmeTarihi", "Tutar" },
                values: new object[,]
                {
                    { 2, true, "Yurt / Kira Payı", 1, 23, "Gider", 10, 1, "Aylik", new DateTime(2026, 11, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), 2800m },
                    { 3, true, "Dijital Abonelikler", 1, 25, "Gider", 10, 1, "Aylik", new DateTime(2026, 11, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), 240m }
                });

            migrationBuilder.InsertData(
                table: "Harcamalar",
                columns: new[] { "Id", "Baslik", "Durum", "FisResmiYolu", "IslemTuru", "KategoriId", "KullaniciId", "Tarih", "TekrarEdenIslemId", "Tutar" },
                values: new object[,]
                {
                    { 101, "Aylık Burs Ödemesi", 1, null, "Gelir", 101, 1, new DateTime(2026, 12, 9, 0, 0, 0, 0, DateTimeKind.Unspecified), null, 4500.00m },
                    { 102, "Freelance Arayüz Tasarımı", 1, null, "Gelir", 103, 1, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), null, 3200.00m },
                    { 103, "Aylık Burs", 1, null, "Gelir", 101, 2, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), null, 3000.00m }
                });

            migrationBuilder.InsertData(
                table: "TekrarEdenIslemler",
                columns: new[] { "Id", "AktifMi", "Baslik", "Durum", "IslemGunu", "IslemTuru", "KategoriId", "KullaniciId", "Periyot", "SonIslenmeTarihi", "Tutar" },
                values: new object[] { 1, true, "Aylık Burs", 1, 6, "Gelir", 101, 1, "Aylik", new DateTime(2026, 12, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), 4500m });

            migrationBuilder.CreateIndex(
                name: "IX_Harcamalar_TekrarEdenIslemId",
                table: "Harcamalar",
                column: "TekrarEdenIslemId");

            migrationBuilder.CreateIndex(
                name: "IX_FinansHedefleri_KullaniciId",
                table: "FinansHedefleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_GelenKutusu_KullaniciId",
                table: "GelenKutusu",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_GunSonuOzetleri_KullaniciId_Tarih",
                table: "GunSonuOzetleri",
                columns: new[] { "KullaniciId", "Tarih" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OnemliGunler_KullaniciId",
                table: "OnemliGunler",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_TekrarEdenIslemler_KategoriId",
                table: "TekrarEdenIslemler",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_TekrarEdenIslemler_KullaniciId",
                table: "TekrarEdenIslemler",
                column: "KullaniciId");

            migrationBuilder.AddForeignKey(
                name: "FK_Harcamalar_TekrarEdenIslemler_TekrarEdenIslemId",
                table: "Harcamalar",
                column: "TekrarEdenIslemId",
                principalTable: "TekrarEdenIslemler",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Harcamalar_TekrarEdenIslemler_TekrarEdenIslemId",
                table: "Harcamalar");

            migrationBuilder.DropTable(
                name: "FinansHedefleri");

            migrationBuilder.DropTable(
                name: "GelenKutusu");

            migrationBuilder.DropTable(
                name: "GunSonuOzetleri");

            migrationBuilder.DropTable(
                name: "OnemliGunler");

            migrationBuilder.DropTable(
                name: "TekrarEdenIslemler");

            migrationBuilder.DropIndex(
                name: "IX_Harcamalar_TekrarEdenIslemId",
                table: "Harcamalar");

            migrationBuilder.DeleteData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 101);

            migrationBuilder.DeleteData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 102);

            migrationBuilder.DeleteData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 103);

            migrationBuilder.DeleteData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 102);

            migrationBuilder.DeleteData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 104);

            migrationBuilder.DeleteData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 101);

            migrationBuilder.DeleteData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 103);

            migrationBuilder.DropColumn(
                name: "AylikButceLimiti",
                table: "Kategoriler");

            migrationBuilder.DropColumn(
                name: "IslemTuru",
                table: "Harcamalar");

            migrationBuilder.DropColumn(
                name: "TekrarEdenIslemId",
                table: "Harcamalar");

            migrationBuilder.UpdateData(
                table: "AjandaMesajlari",
                keyColumn: "Id",
                keyValue: 1,
                column: "Icerik",
                value: "Merhaba, ben Mizan. Aklındakileri tek satırda yazabilirsin: örneğin \"Kahve 140 TL, yarın sunumu bitir\" veya odaklanmakta zorlandığında bana söyleyebilirsin.");

            migrationBuilder.UpdateData(
                table: "AjandaMesajlari",
                keyColumn: "Id",
                keyValue: 2,
                column: "Icerik",
                value: "Merhaba, ben Mizan. Harcama, görev ya da gün içi odak desteğin için buradayım.");
        }
    }
}
