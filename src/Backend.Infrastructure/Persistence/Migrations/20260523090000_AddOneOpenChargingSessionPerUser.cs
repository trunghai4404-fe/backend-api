using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    [Migration("20260523090000_AddOneOpenChargingSessionPerUser")]
    public partial class AddOneOpenChargingSessionPerUser : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX IF NOT EXISTS ux_charging_sessions_one_open_per_user
                ON charging_sessions (user_id)
                WHERE state IN ('CREATED', 'RUNNING', 'PAUSED', 'STOPPED');
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS ux_charging_sessions_one_open_per_user;
                """);
        }
    }
}
