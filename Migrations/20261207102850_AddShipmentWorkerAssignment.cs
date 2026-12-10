using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColdChainMonitor.Migrations
{
    /// <inheritdoc />
    public partial class AddShipmentWorkerAssignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssignedToUserId",
                table: "Shipments",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_AssignedToUserId",
                table: "Shipments",
                column: "AssignedToUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Shipments_AspNetUsers_AssignedToUserId",
                table: "Shipments",
                column: "AssignedToUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Shipments_AspNetUsers_AssignedToUserId",
                table: "Shipments");

            migrationBuilder.DropIndex(
                name: "IX_Shipments_AssignedToUserId",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "AssignedToUserId",
                table: "Shipments");
        }
    }
}
