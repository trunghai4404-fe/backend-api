using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .Annotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund,booking_fee")
                .OldAnnotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .OldAnnotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund");

            migrationBuilder.CreateTable(
                name: "bookings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    charger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_time = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    expiry_time = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    booking_fee = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    distance_km = table.Column<double>(type: "double precision", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "Pending"),
                    booking_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bookings", x => x.id);
                    table.ForeignKey(
                        name: "FK_bookings_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bookings_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_booking_code",
                table: "bookings",
                column: "booking_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bookings_charger_id_status",
                table: "bookings",
                columns: new[] { "charger_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_user_id_status",
                table: "bookings",
                columns: new[] { "user_id", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bookings");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .Annotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund")
                .OldAnnotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .OldAnnotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund,booking_fee");
        }
    }
}
