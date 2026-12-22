using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class MizanV5PanelFinansProfil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AylikTasarrufHedefi",
                table: "Kullanicilar",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailHatirlatmaAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "KayitTarihi",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "ParaBirimi",
                table: "Kullanicilar",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "₺");

            migrationBuilder.AddColumn<string>(
                name: "ProfilResmiYolu",
                table: "Kullanicilar",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TarayiciBildirimAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Telefon",
                table: "Kullanicilar",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unvan",
                table: "Kullanicilar",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KullaniciId",
                table: "Kategoriler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HesaplamaNotu",
                table: "Harcamalar",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 1,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 2,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 3,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 4,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 5,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 101,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 102,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Harcamalar",
                keyColumn: "Id",
                keyValue: 103,
                column: "HesaplamaNotu",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 1,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 2,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 3,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 4,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 5,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 6,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 7,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 8,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 9,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 10,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 101,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 102,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 103,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kategoriler",
                keyColumn: "Id",
                keyValue: 104,
                column: "KullaniciId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AylikTasarrufHedefi", "EmailHatirlatmaAktif", "KayitTarihi", "ParaBirimi", "ProfilResmiYolu", "TarayiciBildirimAktif", "Telefon", "Unvan" },
                values: new object[] { 2500m, true, new DateTime(2026, 12, 1, 9, 0, 0, 0, DateTimeKind.Unspecified), "₺", null, true, null, "Sistem Yöneticisi" });

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AylikTasarrufHedefi", "EmailHatirlatmaAktif", "KayitTarihi", "ParaBirimi", "ProfilResmiYolu", "TarayiciBildirimAktif", "Telefon", "Unvan" },
                values: new object[] { 1000m, true, new DateTime(2026, 12, 1, 9, 0, 0, 0, DateTimeKind.Unspecified), "₺", null, true, null, "YBS Öğrencisi" });

            migrationBuilder.CreateIndex(
                name: "IX_Kategoriler_KullaniciId",
                table: "Kategoriler",
                column: "KullaniciId");

            migrationBuilder.AddForeignKey(
                name: "FK_Kategoriler_Kullanicilar_KullaniciId",
                table: "Kategoriler",
                column: "KullaniciId",
                principalTable: "Kullanicilar",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Kategoriler_Kullanicilar_KullaniciId",
                table: "Kategoriler");

            migrationBuilder.DropIndex(
                name: "IX_Kategoriler_KullaniciId",
                table: "Kategoriler");

            migrationBuilder.DropColumn(
                name: "AylikTasarrufHedefi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "EmailHatirlatmaAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "KayitTarihi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "ParaBirimi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "ProfilResmiYolu",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "TarayiciBildirimAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "Telefon",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "Unvan",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "KullaniciId",
                table: "Kategoriler");

            migrationBuilder.DropColumn(
                name: "HesaplamaNotu",
                table: "Harcamalar");
        }
    }
}
