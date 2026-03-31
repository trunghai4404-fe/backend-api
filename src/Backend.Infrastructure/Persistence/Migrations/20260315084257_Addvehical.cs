using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Addvehical : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "vehicle_model_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "vehicle_models",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    brand = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    model_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    battery_capacity_kwh = table.Column<double>(type: "double precision", nullable: false),
                    energy_consumption_kwh_per_km = table.Column<double>(type: "double precision", nullable: false),
                    image_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_models", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_users_vehicle_model_id",
                table: "users",
                column: "vehicle_model_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_models_brand_model_name",
                table: "vehicle_models",
                columns: new[] { "brand", "model_name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_users_vehicle_models_vehicle_model_id",
                table: "users",
                column: "vehicle_model_id",
                principalTable: "vehicle_models",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_users_vehicle_models_vehicle_model_id",
                table: "users");

            migrationBuilder.DropTable(
                name: "vehicle_models");

            migrationBuilder.DropIndex(
                name: "IX_users_vehicle_model_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "vehicle_model_id",
                table: "users");
        }
    }
}
