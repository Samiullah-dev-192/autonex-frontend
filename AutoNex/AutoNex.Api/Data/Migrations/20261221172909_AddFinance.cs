using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoNex.Api.Data.Migrations
{
    public partial class AddFinance : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedAt",
                table: "RepairJobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartsCostJson",
                table: "RepairJobs",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<decimal>(
                name: "AverageCost",
                table: "InventoryItems",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "InventoryPurchases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InventoryItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ItemName = table.Column<string>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitCost = table.Column<decimal>(type: "TEXT", nullable: false),
                    TotalCost = table.Column<decimal>(type: "TEXT", nullable: false),
                    PurchasedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryPurchases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InventoryPurchases_InventoryItems_InventoryItemId",
                        column: x => x.InventoryItemId,
                        principalTable: "InventoryItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperatingExpenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MechanicId = table.Column<Guid>(type: "TEXT", nullable: true),
                    MechanicName = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperatingExpenses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperatingExpenses_Mechanics_MechanicId",
                        column: x => x.MechanicId,
                        principalTable: "Mechanics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RepairJobs_AcceptedAt",
                table: "RepairJobs",
                column: "AcceptedAt");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryPurchases_InventoryItemId",
                table: "InventoryPurchases",
                column: "InventoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryPurchases_PurchasedAt",
                table: "InventoryPurchases",
                column: "PurchasedAt");

            migrationBuilder.CreateIndex(
                name: "IX_OperatingExpenses_ExpenseDate",
                table: "OperatingExpenses",
                column: "ExpenseDate");

            migrationBuilder.CreateIndex(
                name: "IX_OperatingExpenses_MechanicId",
                table: "OperatingExpenses",
                column: "MechanicId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryPurchases");

            migrationBuilder.DropTable(
                name: "OperatingExpenses");

            migrationBuilder.DropIndex(
                name: "IX_RepairJobs_AcceptedAt",
                table: "RepairJobs");

            migrationBuilder.DropColumn(
                name: "AcceptedAt",
                table: "RepairJobs");

            migrationBuilder.DropColumn(
                name: "PartsCostJson",
                table: "RepairJobs");

            migrationBuilder.DropColumn(
                name: "AverageCost",
                table: "InventoryItems");
        }
    }
}
