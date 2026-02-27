using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "charging_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    charger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    state = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "CREATED"),
                    start_at = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    end_at = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    energy_kwh = table.Column<decimal>(type: "numeric(12,6)", nullable: false, defaultValue: 0m),
                    cost = table.Column<decimal>(type: "numeric(12,2)", nullable: false, defaultValue: 0m),
                    last_energy_wh_total = table.Column<decimal>(type: "numeric(18,3)", nullable: true),
                    target_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "VND"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_charging_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_charging_sessions_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "charger_commands",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    charger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    requested_at = table.Column<DateTime>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    acked_at = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    failed_at = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    request_payload = table.Column<string>(type: "text", nullable: true),
                    response_payload = table.Column<string>(type: "text", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_charger_commands", x => x.id);
                    table.ForeignKey(
                        name: "FK_charger_commands_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_charger_commands_charging_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "charging_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "charging_telemetry",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    charger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ts = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    voltage = table.Column<decimal>(type: "numeric(12,3)", nullable: true),
                    current = table.Column<decimal>(type: "numeric(12,3)", nullable: true),
                    power_w = table.Column<decimal>(type: "numeric(18,3)", nullable: true),
                    energy_wh_total = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    temperature_c = table.Column<decimal>(type: "numeric(12,3)", nullable: true),
                    payload_json = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_charging_telemetry", x => x.id);
                    table.ForeignKey(
                        name: "FK_charging_telemetry_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_charging_telemetry_charging_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "charging_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "VND"),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "UNPAID"),
                    paid_at = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoices", x => x.id);
                    table.ForeignKey(
                        name: "FK_invoices_charging_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "charging_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_charger_commands_charger_id",
                table: "charger_commands",
                column: "charger_id");

            migrationBuilder.CreateIndex(
                name: "IX_charger_commands_charger_id_status",
                table: "charger_commands",
                columns: new[] { "charger_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_charger_commands_session_id",
                table: "charger_commands",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "IX_charging_sessions_charger_id",
                table: "charging_sessions",
                column: "charger_id");

            migrationBuilder.CreateIndex(
                name: "IX_charging_sessions_user_id",
                table: "charging_sessions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_charging_telemetry_charger_id_ts",
                table: "charging_telemetry",
                columns: new[] { "charger_id", "ts" });

            migrationBuilder.CreateIndex(
                name: "IX_charging_telemetry_session_id",
                table: "charging_telemetry",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_session_id",
                table: "invoices",
                column: "session_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "charger_commands");

            migrationBuilder.DropTable(
                name: "charging_telemetry");

            migrationBuilder.DropTable(
                name: "invoices");

            migrationBuilder.DropTable(
                name: "charging_sessions");
        }
    }
}
