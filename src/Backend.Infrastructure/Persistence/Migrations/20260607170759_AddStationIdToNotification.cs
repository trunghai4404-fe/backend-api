using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStationIdToNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "station_id",
                table: "notifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_station_id",
                table: "notifications",
                column: "station_id");

            migrationBuilder.AddForeignKey(
                name: "FK_notifications_stations_station_id",
                table: "notifications",
                column: "station_id",
                principalTable: "stations",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_notifications_stations_station_id",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "IX_notifications_station_id",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "station_id",
                table: "notifications");
        }
    }
}
