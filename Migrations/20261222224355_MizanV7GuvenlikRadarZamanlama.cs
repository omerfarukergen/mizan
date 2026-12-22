using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mizan.Migrations
{
    /// <inheritdoc />
    public partial class MizanV7GuvenlikRadarZamanlama : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Parola",
                table: "Kullanicilar",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<int>(
                name: "KritikMailBeklemeDakika",
                table: "Kullanicilar",
                type: "int",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<bool>(
                name: "RadarAksamAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "RadarAksamSaat",
                table: "Kullanicilar",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "19:30");

            migrationBuilder.AddColumn<bool>(
                name: "RadarOgleAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "RadarOgleSaat",
                table: "Kullanicilar",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "13:00");

            migrationBuilder.AddColumn<bool>(
                name: "RadarSabahAktif",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "RadarSabahSaat",
                table: "Kullanicilar",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "08:30");

            migrationBuilder.AddColumn<DateTime>(
                name: "SonKritikMailTarihi",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SonRadarSlotAnahtari",
                table: "Kullanicilar",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "KritikMailBeklemeDakika", "RadarAksamAktif", "RadarAksamSaat", "RadarOgleAktif", "RadarOgleSaat", "RadarSabahAktif", "RadarSabahSaat", "SonKritikMailTarihi", "SonRadarSlotAnahtari" },
                values: new object[] { 60, true, "19:30", true, "13:00", true, "08:30", null, null });

            migrationBuilder.UpdateData(
                table: "Kullanicilar",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "KritikMailBeklemeDakika", "RadarAksamAktif", "RadarAksamSaat", "RadarOgleAktif", "RadarOgleSaat", "RadarSabahAktif", "RadarSabahSaat", "SonKritikMailTarihi", "SonRadarSlotAnahtari" },
                values: new object[] { 60, true, "19:30", true, "13:00", true, "08:30", null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KritikMailBeklemeDakika",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarAksamAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarAksamSaat",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarOgleAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarOgleSaat",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarSabahAktif",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "RadarSabahSaat",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "SonKritikMailTarihi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "SonRadarSlotAnahtari",
                table: "Kullanicilar");

            migrationBuilder.AlterColumn<string>(
                name: "Parola",
                table: "Kullanicilar",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256);
        }
    }
}
