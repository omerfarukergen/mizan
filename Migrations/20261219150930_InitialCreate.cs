using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Kategoriler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KategoriAdi = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Tur = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kategoriler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciAdi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Parola = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AdSoyad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Rol = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AjandaMesajlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Icerik = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Gonderen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AjandaMesajlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AjandaMesajlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Gorevler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SonTarih = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Oncelik = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TamamlandiMi = table.Column<bool>(type: "bit", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KategoriId = table.Column<int>(type: "int", nullable: true),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gorevler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gorevler_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Gorevler_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Harcamalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Tutar = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FisResmiYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KategoriId = table.Column<int>(type: "int", nullable: true),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Harcamalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Harcamalar_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Harcamalar_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SabitlendiMi = table.Column<bool>(type: "bit", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    KategoriId = table.Column<int>(type: "int", nullable: true),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notlar_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Notlar_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "Durum", "KategoriAdi", "Tur" },
                values: new object[,]
                {
                    { 1, 1, "Ders Notları", "Not" },
                    { 2, 1, "Fikirler", "Not" },
                    { 3, 1, "Kişisel", "Not" },
                    { 4, 1, "Okul", "Gorev" },
                    { 5, 1, "Kişisel", "Gorev" },
                    { 6, 1, "Proje", "Gorev" },
                    { 7, 1, "Yeme-İçme", "Harcama" },
                    { 8, 1, "Ulaşım", "Harcama" },
                    { 9, 1, "Eğitim", "Harcama" },
                    { 10, 1, "Diğer", "Harcama" }
                });

            migrationBuilder.InsertData(
                table: "Kullanicilar",
                columns: new[] { "Id", "AdSoyad", "Durum", "KullaniciAdi", "Parola", "Rol" },
                values: new object[,]
                {
                    { 1, "Mizan Yönetici", 1, "admin", "1234", "Admin" },
                    { 2, "Ahmet Yılmaz", 1, "kullanici", "1234", "User" }
                });

            migrationBuilder.InsertData(
                table: "AjandaMesajlari",
                columns: new[] { "Id", "Gonderen", "Icerik", "KullaniciId", "Tarih" },
                values: new object[,]
                {
                    { 1, "Asistan", "Merhaba, ben Mizan. Aklındakileri tek satırda yazabilirsin: örneğin \"Kahve 140 TL, yarın sunumu bitir\" veya odaklanmakta zorlandığında bana söyleyebilirsin.", 1, new DateTime(2026, 12, 19, 9, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, "Asistan", "Merhaba, ben Mizan. Harcama, görev ya da gün içi odak desteğin için buradayım.", 2, new DateTime(2026, 12, 19, 9, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.InsertData(
                table: "Gorevler",
                columns: new[] { "Id", "Aciklama", "Baslik", "Durum", "KategoriId", "KullaniciId", "Oncelik", "SonTarih", "TamamlandiMi" },
                values: new object[,]
                {
                    { 1, "Mimari diyagram ve canlı demo akışını son kez kontrol et.", "Proje sunum slaytlarını tamamla", 1, 6, 1, "Yuksek", new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), false },
                    { 2, "EF Core migration komutlarını özetle.", "Veritabanı yedekleme notlarını oku", 1, 4, 1, "Orta", new DateTime(2026, 12, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), false },
                    { 3, "Bu ayki yeme-içme ve ulaşım fişlerini gözden geçir.", "Haftalık bütçe kontrolü yap", 1, 5, 1, "Dusuk", new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), true },
                    { 4, "PDF çıktısını sisteme yükle.", "Ders ödevini teslim et", 1, 4, 2, "Yuksek", new DateTime(2026, 12, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), false },
                    { 5, "Akşam ekranı kapattıktan sonra.", "30 dakika kitap oku", 1, 5, 2, "Dusuk", new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), false }
                });

            migrationBuilder.InsertData(
                table: "Harcamalar",
                columns: new[] { "Id", "Baslik", "Durum", "FisResmiYolu", "KategoriId", "KullaniciId", "Tarih", "Tutar" },
                values: new object[,]
                {
                    { 1, "Filtre Kahve", 1, null, 7, 1, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), 140.00m },
                    { 2, "Aylık Ulaşım Kartı Dolumu", 1, null, 8, 1, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), 750.00m },
                    { 3, "Temiz Kod Kitabı", 1, null, 9, 1, new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), 385.50m },
                    { 4, "Öğle Yemeği", 1, null, 7, 2, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), 260.00m },
                    { 5, "Metro & Otobüs", 1, null, 8, 2, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Unspecified), 95.00m }
                });

            migrationBuilder.InsertData(
                table: "Notlar",
                columns: new[] { "Id", "Baslik", "Durum", "GuncellemeTarihi", "Icerik", "KategoriId", "KullaniciId", "OlusturmaTarihi", "SabitlendiMi" },
                values: new object[,]
                {
                    { 1, "Haftalık Odak Planı", 1, new DateTime(2026, 12, 19, 9, 0, 0, 0, DateTimeKind.Unspecified), "Bu hafta dikkatimi dağıtan bildirimleri kapatıp günde en az iki 45 dakikalık derin çalışma bloğu ayıracağım.\n\n- Sabah ilk iş: En zor görevi 15 dakikalık küçük bir adımla başlat.\n- Öğleden sonra: Ders notlarını temize çek.\n- Akşam: Günlük harcamaları ve yarının 3 önceliğini Mizan'a işle.", 3, 1, new DateTime(2026, 12, 17, 9, 0, 0, 0, DateTimeKind.Unspecified), true },
                    { 2, "ASP.NET Core MVC Mimari Notları", 1, new DateTime(2026, 12, 19, 6, 0, 0, 0, DateTimeKind.Unspecified), "Dependency Injection ile servisleri arayüzler üzerinden tanımlamak test edilebilirliği ve genişletilebilirliği artırır.\n\nViewComponent'ler, Layout içinde veritabanı verisi göstermek için Partial View'lara göre çok daha temiz bir çözümdür.", 1, 1, new DateTime(2026, 12, 18, 9, 0, 0, 0, DateTimeKind.Unspecified), false },
                    { 3, "Sade Çalışma Rutini", 1, new DateTime(2026, 12, 19, 9, 0, 0, 0, DateTimeKind.Unspecified), "Masada sadece su, defter ve açık olan tek bir sekme.\n\nOdaklanmakta zorlandığında 15 dakikalık bir zamanlayıcı aç ve yalnızca ilk paragrafı yaz.", 2, 2, new DateTime(2026, 12, 18, 9, 0, 0, 0, DateTimeKind.Unspecified), true }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AjandaMesajlari_KullaniciId",
                table: "AjandaMesajlari",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_KategoriId",
                table: "Gorevler",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_KullaniciId",
                table: "Gorevler",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Harcamalar_KategoriId",
                table: "Harcamalar",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Harcamalar_KullaniciId",
                table: "Harcamalar",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_KullaniciAdi",
                table: "Kullanicilar",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notlar_KategoriId",
                table: "Notlar",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Notlar_KullaniciId",
                table: "Notlar",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AjandaMesajlari");

            migrationBuilder.DropTable(
                name: "Gorevler");

            migrationBuilder.DropTable(
                name: "Harcamalar");

            migrationBuilder.DropTable(
                name: "Notlar");

            migrationBuilder.DropTable(
                name: "Kategoriler");

            migrationBuilder.DropTable(
                name: "Kullanicilar");
        }
    }
}
