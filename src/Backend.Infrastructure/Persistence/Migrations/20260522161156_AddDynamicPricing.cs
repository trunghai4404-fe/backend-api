using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDynamicPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "dynamic_pricing_enabled",
                table: "stations",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "applied_price_per_kwh",
                table: "charging_sessions",
                type: "numeric(12,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pricing_snapshot_json",
                table: "charging_sessions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "dynamic_pricing_enabled",
                table: "chargers",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "pricing_calculation_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    station_id = table.Column<Guid>(type: "uuid", nullable: false),
                    charger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    base_price_per_kwh = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    time_multiplier = table.Column<decimal>(type: "numeric(8,4)", nullable: false, defaultValue: 1m),
                    occupancy_multiplier = table.Column<decimal>(type: "numeric(8,4)", nullable: false, defaultValue: 1m),
                    holiday_multiplier = table.Column<decimal>(type: "numeric(8,4)", nullable: false, defaultValue: 1m),
                    final_price_per_kwh = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    occupancy_rate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    applied_rules_json = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                    calculated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pricing_calculation_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_pricing_calculation_logs_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pricing_calculation_logs_charging_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "charging_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_pricing_calculation_logs_stations_station_id",
                        column: x => x.station_id,
                        principalTable: "stations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pricing_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    rule_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    scope_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    station_id = table.Column<Guid>(type: "uuid", nullable: true),
                    charger_id = table.Column<Guid>(type: "uuid", nullable: true),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    multiplier = table.Column<decimal>(type: "numeric(8,4)", nullable: true),
                    fixed_price_per_kwh = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    min_price_per_kwh = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    max_price_per_kwh = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    start_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    end_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pricing_rules", x => x.id);
                    table.ForeignKey(
                        name: "FK_pricing_rules_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_pricing_rules_stations_station_id",
                        column: x => x.station_id,
                        principalTable: "stations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pricing_holidays",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pricing_rule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    holiday_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: true),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: true),
                    multiplier = table.Column<decimal>(type: "numeric(8,4)", nullable: false, defaultValue: 1m),
                    fixed_price_per_kwh = table.Column<decimal>(type: "numeric(12,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pricing_holidays", x => x.id);
                    table.ForeignKey(
                        name: "FK_pricing_holidays_pricing_rules_pricing_rule_id",
                        column: x => x.pricing_rule_id,
                        principalTable: "pricing_rules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pricing_occupancy_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pricing_rule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    min_occupancy_rate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    max_occupancy_rate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    multiplier = table.Column<decimal>(type: "numeric(8,4)", nullable: false, defaultValue: 1m),
                    label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pricing_occupancy_rules", x => x.id);
                    table.ForeignKey(
                        name: "FK_pricing_occupancy_rules_pricing_rules_pricing_rule_id",
                        column: x => x.pricing_rule_id,
                        principalTable: "pricing_rules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pricing_time_windows",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pricing_rule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    day_of_week = table.Column<int>(type: "integer", nullable: true),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    multiplier = table.Column<decimal>(type: "numeric(8,4)", nullable: false, defaultValue: 1m),
                    fixed_price_per_kwh = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pricing_time_windows", x => x.id);
                    table.ForeignKey(
                        name: "FK_pricing_time_windows_pricing_rules_pricing_rule_id",
                        column: x => x.pricing_rule_id,
                        principalTable: "pricing_rules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pricing_calculation_logs_calculated_at",
                table: "pricing_calculation_logs",
                column: "calculated_at");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_calculation_logs_charger_id",
                table: "pricing_calculation_logs",
                column: "charger_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_calculation_logs_session_id",
                table: "pricing_calculation_logs",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_calculation_logs_station_id",
                table: "pricing_calculation_logs",
                column: "station_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_calculation_logs_user_id",
                table: "pricing_calculation_logs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_holidays_holiday_date",
                table: "pricing_holidays",
                column: "holiday_date");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_holidays_pricing_rule_id",
                table: "pricing_holidays",
                column: "pricing_rule_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_occupancy_rules_pricing_rule_id",
                table: "pricing_occupancy_rules",
                column: "pricing_rule_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_rules_charger_id",
                table: "pricing_rules",
                column: "charger_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_rules_rule_type_scope_type_is_active",
                table: "pricing_rules",
                columns: new[] { "rule_type", "scope_type", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_pricing_rules_station_id",
                table: "pricing_rules",
                column: "station_id");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_time_windows_pricing_rule_id",
                table: "pricing_time_windows",
                column: "pricing_rule_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pricing_calculation_logs");

            migrationBuilder.DropTable(
                name: "pricing_holidays");

            migrationBuilder.DropTable(
                name: "pricing_occupancy_rules");

            migrationBuilder.DropTable(
                name: "pricing_time_windows");

            migrationBuilder.DropTable(
                name: "pricing_rules");

            migrationBuilder.DropColumn(
                name: "dynamic_pricing_enabled",
                table: "stations");

            migrationBuilder.DropColumn(
                name: "applied_price_per_kwh",
                table: "charging_sessions");

            migrationBuilder.DropColumn(
                name: "pricing_snapshot_json",
                table: "charging_sessions");

            migrationBuilder.DropColumn(
                name: "dynamic_pricing_enabled",
                table: "chargers");
        }
    }
}
