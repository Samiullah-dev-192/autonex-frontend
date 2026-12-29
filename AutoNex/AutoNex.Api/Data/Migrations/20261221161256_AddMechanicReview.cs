using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoNex.Api.Data.Migrations
{
    public partial class AddMechanicReview : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MechanicComment",
                table: "Reviews",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "MechanicRating",
                table: "Reviews",
                type: "INTEGER",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MechanicComment",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "MechanicRating",
                table: "Reviews");
        }
    }
}
