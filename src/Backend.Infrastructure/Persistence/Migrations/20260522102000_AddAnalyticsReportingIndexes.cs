using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    [Migration("20260522102000_AddAnalyticsReportingIndexes")]
    public partial class AddAnalyticsReportingIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE INDEX IF NOT EXISTS idx_invoices_paid_at_status
                ON invoices (paid_at, status);

                CREATE INDEX IF NOT EXISTS idx_invoices_session_id
                ON invoices (session_id);

                CREATE INDEX IF NOT EXISTS idx_invoices_user_id_paid_at
                ON invoices (user_id, paid_at);

                CREATE INDEX IF NOT EXISTS idx_invoices_user_voucher_id
                ON invoices (user_voucher_id);

                CREATE INDEX IF NOT EXISTS idx_invoices_paid_only_paid_at
                ON invoices (paid_at)
                WHERE status = 'PAID';

                CREATE INDEX IF NOT EXISTS idx_charging_sessions_start_at
                ON charging_sessions (start_at);

                CREATE INDEX IF NOT EXISTS idx_charging_sessions_charger_start
                ON charging_sessions (charger_id, start_at);

                CREATE INDEX IF NOT EXISTS idx_charging_sessions_user_start
                ON charging_sessions (user_id, start_at);

                CREATE INDEX IF NOT EXISTS idx_charging_sessions_state_start
                ON charging_sessions (state, start_at);

                CREATE INDEX IF NOT EXISTS idx_chargers_station_id
                ON chargers (station_id);

                CREATE INDEX IF NOT EXISTS idx_chargers_status
                ON chargers (status);

                CREATE INDEX IF NOT EXISTS idx_bookings_start_time_status
                ON bookings (start_time, status);

                CREATE INDEX IF NOT EXISTS idx_bookings_charger_start
                ON bookings (charger_id, start_time);

                CREATE INDEX IF NOT EXISTS idx_bookings_user_start
                ON bookings (user_id, start_time);

                CREATE INDEX IF NOT EXISTS idx_payment_transactions_type_status_created
                ON "PaymentTransactions" ("Type", "Status", "CreatedAt");

                CREATE INDEX IF NOT EXISTS idx_payment_transactions_user_created
                ON "PaymentTransactions" ("UserId", "CreatedAt");

                CREATE INDEX IF NOT EXISTS idx_wallet_transactions_wallet_created
                ON "WalletTransactions" ("WalletId", "CreatedAt");

                CREATE INDEX IF NOT EXISTS idx_wallet_transactions_txtype_created
                ON "WalletTransactions" ("TxType", "CreatedAt");

                CREATE INDEX IF NOT EXISTS idx_users_created_at
                ON users (created_at);

                CREATE INDEX IF NOT EXISTS idx_user_memberships_tier_id
                ON user_memberships (tier_id);

                CREATE INDEX IF NOT EXISTS idx_user_memberships_lifetime_points
                ON user_memberships (lifetime_points);

                CREATE INDEX IF NOT EXISTS idx_user_vouchers_status_created
                ON user_vouchers (status, created_at);

                CREATE INDEX IF NOT EXISTS idx_user_vouchers_template_status
                ON user_vouchers (voucher_template_id, status);

                CREATE INDEX IF NOT EXISTS idx_user_vouchers_user_status
                ON user_vouchers (user_id, status);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS idx_user_vouchers_user_status;
                DROP INDEX IF EXISTS idx_user_vouchers_template_status;
                DROP INDEX IF EXISTS idx_user_vouchers_status_created;
                DROP INDEX IF EXISTS idx_user_memberships_lifetime_points;
                DROP INDEX IF EXISTS idx_user_memberships_tier_id;
                DROP INDEX IF EXISTS idx_users_created_at;
                DROP INDEX IF EXISTS idx_wallet_transactions_txtype_created;
                DROP INDEX IF EXISTS idx_wallet_transactions_wallet_created;
                DROP INDEX IF EXISTS idx_payment_transactions_user_created;
                DROP INDEX IF EXISTS idx_payment_transactions_type_status_created;
                DROP INDEX IF EXISTS idx_bookings_user_start;
                DROP INDEX IF EXISTS idx_bookings_charger_start;
                DROP INDEX IF EXISTS idx_bookings_start_time_status;
                DROP INDEX IF EXISTS idx_chargers_status;
                DROP INDEX IF EXISTS idx_chargers_station_id;
                DROP INDEX IF EXISTS idx_charging_sessions_state_start;
                DROP INDEX IF EXISTS idx_charging_sessions_user_start;
                DROP INDEX IF EXISTS idx_charging_sessions_charger_start;
                DROP INDEX IF EXISTS idx_charging_sessions_start_at;
                DROP INDEX IF EXISTS idx_invoices_paid_only_paid_at;
                DROP INDEX IF EXISTS idx_invoices_user_voucher_id;
                DROP INDEX IF EXISTS idx_invoices_user_id_paid_at;
                DROP INDEX IF EXISTS idx_invoices_session_id;
                DROP INDEX IF EXISTS idx_invoices_paid_at_status;
                """);
        }
    }
}

