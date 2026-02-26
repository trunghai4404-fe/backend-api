using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user");

            migrationBuilder.CreateTable(
                name: "stations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    address = table.Column<string>(type: "text", nullable: false),
                    lat = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: true),
                    lng = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stations", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stations");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user");
        }
    }
}
