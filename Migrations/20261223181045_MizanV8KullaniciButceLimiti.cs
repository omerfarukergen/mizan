using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class MizanV8KullaniciButceLimiti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KullaniciButceLimitleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AylikLimit = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    KategoriId = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciButceLimitleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KullaniciButceLimitleri_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KullaniciButceLimitleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciButceLimitleri_KategoriId",
                table: "KullaniciButceLimitleri",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciButceLimitleri_KullaniciId_KategoriId",
                table: "KullaniciButceLimitleri",
                columns: new[] { "KullaniciId", "KategoriId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KullaniciButceLimitleri");
        }
    }
}
