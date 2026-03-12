using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class update_payment_type : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .Annotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund")
                .OldAnnotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund");

            migrationBuilder.AddColumn<Guid>(
                name: "TargetId",
                table: "PaymentTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "PaymentTransactions",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetId",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "PaymentTransactions");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund")
                .OldAnnotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .OldAnnotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund");
        }
    }
}
