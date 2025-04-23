using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Project_Display_MVC.Migrations
{
    /// <inheritdoc />
    public partial class wijzigingadminenvideo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Videos_Admins_AdminId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_AdminId",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "Videos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "Videos",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Videos_AdminId",
                table: "Videos",
                column: "AdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_Videos_Admins_AdminId",
                table: "Videos",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id");
        }
    }
}
