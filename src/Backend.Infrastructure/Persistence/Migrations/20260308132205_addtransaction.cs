using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class addtransaction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund");

            migrationBuilder.CreateTable(
                name: "PaymentTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderTransactionId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_UserId",
                table: "PaymentTransactions",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentTransactions");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund")
                .OldAnnotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund");
        }
    }
}
