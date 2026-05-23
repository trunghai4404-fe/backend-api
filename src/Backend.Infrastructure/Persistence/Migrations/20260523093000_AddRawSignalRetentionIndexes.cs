using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    [Migration("20260523093000_AddRawSignalRetentionIndexes")]
    public partial class AddRawSignalRetentionIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE INDEX IF NOT EXISTS idx_charger_heartbeats_ts
                ON charger_heartbeats (ts);

                CREATE INDEX IF NOT EXISTS idx_charging_telemetry_ts
                ON charging_telemetry (ts);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS idx_charging_telemetry_ts;
                DROP INDEX IF EXISTS idx_charger_heartbeats_ts;
                """);
        }
    }
}
