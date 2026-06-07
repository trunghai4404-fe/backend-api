using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStationSuggestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "station_suggestion_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    station_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notification_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_latitude = table.Column<decimal>(type: "numeric(10,6)", nullable: false),
                    user_longitude = table.Column<decimal>(type: "numeric(10,6)", nullable: false),
                    distance_km = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    available_chargers = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_station_suggestion_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_station_suggestion_logs_notifications_notification_id",
                        column: x => x.notification_id,
                        principalTable: "notifications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_station_suggestion_logs_stations_station_id",
                        column: x => x.station_id,
                        principalTable: "stations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_station_suggestion_logs_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_locations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    latitude = table.Column<decimal>(type: "numeric(10,6)", nullable: false),
                    longitude = table.Column<decimal>(type: "numeric(10,6)", nullable: false),
                    accuracy = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_locations", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_locations_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_notification_preferences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nearby_station_suggestion_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    promotion_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    session_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    payment_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_notification_preferences", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_notification_preferences_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_station_suggestion_logs_notification_id",
                table: "station_suggestion_logs",
                column: "notification_id");

            migrationBuilder.CreateIndex(
                name: "IX_station_suggestion_logs_sent_at",
                table: "station_suggestion_logs",
                column: "sent_at");

            migrationBuilder.CreateIndex(
                name: "IX_station_suggestion_logs_station_id",
                table: "station_suggestion_logs",
                column: "station_id");

            migrationBuilder.CreateIndex(
                name: "IX_station_suggestion_logs_user_id",
                table: "station_suggestion_logs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_station_suggestion_logs_user_id_sent_at",
                table: "station_suggestion_logs",
                columns: new[] { "user_id", "sent_at" });

            migrationBuilder.CreateIndex(
                name: "IX_station_suggestion_logs_user_id_station_id_sent_at",
                table: "station_suggestion_logs",
                columns: new[] { "user_id", "station_id", "sent_at" });

            migrationBuilder.CreateIndex(
                name: "IX_user_locations_user_id",
                table: "user_locations",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_notification_preferences_user_id",
                table: "user_notification_preferences",
                column: "user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "station_suggestion_logs");

            migrationBuilder.DropTable(
                name: "user_locations");

            migrationBuilder.DropTable(
                name: "user_notification_preferences");
        }
    }
}
