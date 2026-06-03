using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUnaccentExtension : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .Annotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund,booking_fee,withdraw")
                .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
                .OldAnnotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .OldAnnotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund,booking_fee,withdraw");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .Annotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .Annotation("Npgsql:Enum:station_status", "active,inactive")
                .Annotation("Npgsql:Enum:user_role", "admin,operator,user")
                .Annotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund,booking_fee,withdraw")
                .OldAnnotation("Npgsql:Enum:payment_status", "pending,success,failed")
                .OldAnnotation("Npgsql:Enum:payment_type", "topup,invoice_payment")
                .OldAnnotation("Npgsql:Enum:station_status", "active,inactive")
                .OldAnnotation("Npgsql:Enum:user_role", "admin,operator,user")
                .OldAnnotation("Npgsql:Enum:wallet_tx_type", "topup,payment,refund,booking_fee,withdraw")
                .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");
        }
    }
}
