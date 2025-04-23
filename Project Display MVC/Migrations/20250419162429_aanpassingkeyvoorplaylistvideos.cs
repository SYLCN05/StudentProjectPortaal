using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Project_Display_MVC.Migrations
{
    /// <inheritdoc />
    public partial class aanpassingkeyvoorplaylistvideos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_PlaylistVideos",
                table: "PlaylistVideos");

            migrationBuilder.DropIndex(
                name: "IX_PlaylistVideos_PlaylistId",
                table: "PlaylistVideos");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "PlaylistVideos");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PlaylistVideos",
                table: "PlaylistVideos",
                columns: new[] { "PlaylistId", "VideoId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_PlaylistVideos",
                table: "PlaylistVideos");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "PlaylistVideos",
                type: "integer",
                nullable: false,
                defaultValue: 0)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddPrimaryKey(
                name: "PK_PlaylistVideos",
                table: "PlaylistVideos",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PlaylistVideos_PlaylistId",
                table: "PlaylistVideos",
                column: "PlaylistId");
        }
    }
}
