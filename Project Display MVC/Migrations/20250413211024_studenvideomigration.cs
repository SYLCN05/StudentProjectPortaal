using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Project_Display_MVC.Migrations
{
    /// <inheritdoc />
    public partial class studenvideomigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Studenten",
                columns: new[] { "Id", "Email" },
                values: new object[,]
                {
                    { 1, "S1195133@student.windesheim.nl" },
                    { 2, "S1182823@student.windesheim.nl" },
                    { 3, "S1193847@student.windesheim.nl" }
                });

            migrationBuilder.InsertData(
                table: "Videos",
                columns: new[] { "Id", "Beschrijving", "Goedgekeurd", "StudentId", "Title", "UploadDatum", "VideoPad" },
                values: new object[,]
                {
                    { 1, "Dit is een beschrijving", false, 1, "TestVideo1", new DateTime(2025, 4, 12, 13, 30, 0, 0, DateTimeKind.Utc), "/videos/Testvideo1.mp4" },
                    { 2, "Dit is ook een beschrijving", false, 2, "TestVideo2", new DateTime(2025, 4, 14, 12, 30, 0, 0, DateTimeKind.Utc), "/videos/Testvideo2.mp4" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Studenten",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Videos",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Videos",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Studenten",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Studenten",
                keyColumn: "Id",
                keyValue: 2);
        }
    }
}
