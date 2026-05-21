using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoyaltyVoucherMembership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount",
                table: "invoices",
                type: "numeric(12,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "original_amount",
                table: "invoices",
                type: "numeric(12,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "user_voucher_id",
                table: "invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("UPDATE invoices SET original_amount = amount WHERE original_amount = 0");

            migrationBuilder.CreateTable(
                name: "membership_tiers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    level = table.Column<int>(type: "integer", nullable: false),
                    min_lifetime_points = table.Column<int>(type: "integer", nullable: false),
                    point_multiplier = table.Column<decimal>(type: "numeric(5,2)", nullable: false, defaultValue: 1m),
                    charging_discount_percent = table.Column<decimal>(type: "numeric(5,2)", nullable: false, defaultValue: 0m),
                    booking_discount_percent = table.Column<decimal>(type: "numeric(5,2)", nullable: false, defaultValue: 0m),
                    priority_booking = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    benefit_description = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_tiers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "voucher_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    discount_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    discount_value = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    max_discount_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    min_invoice_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    applicable_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    usage_limit = table.Column<int>(type: "integer", nullable: true),
                    used_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_memberships",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    current_points = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    lifetime_points = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    redeemed_points = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    expired_points = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    last_earned_points_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    tier_achieved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_memberships", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_memberships_membership_tiers_tier_id",
                        column: x => x.tier_id,
                        principalTable: "membership_tiers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_memberships_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_vouchers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    voucher_template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    voucher_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    issued_from = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    expired_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    used_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_vouchers", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_vouchers_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_user_vouchers_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_vouchers_voucher_templates_voucher_template_id",
                        column: x => x.voucher_template_id,
                        principalTable: "voucher_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "voucher_exchange_options",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    voucher_template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    points_required = table.Column<int>(type: "integer", nullable: false),
                    quantity_limit = table.Column<int>(type: "integer", nullable: true),
                    redeemed_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    required_tier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    valid_days = table.Column<int>(type: "integer", nullable: false, defaultValue: 30),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    start_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    end_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_exchange_options", x => x.id);
                    table.ForeignKey(
                        name: "FK_voucher_exchange_options_membership_tiers_required_tier_id",
                        column: x => x.required_tier_id,
                        principalTable: "membership_tiers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_voucher_exchange_options_voucher_templates_voucher_template~",
                        column: x => x.voucher_template_id,
                        principalTable: "voucher_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "point_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    points = table.Column<int>(type: "integer", nullable: false),
                    balance_after = table.Column<int>(type: "integer", nullable: false),
                    source_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    expired_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_point_transactions", x => x.id);
                    table.ForeignKey(
                        name: "FK_point_transactions_user_memberships_membership_id",
                        column: x => x.membership_id,
                        principalTable: "user_memberships",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_point_transactions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "voucher_redemptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    exchange_option_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_voucher_id = table.Column<Guid>(type: "uuid", nullable: true),
                    points_used = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    redeemed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_redemptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_voucher_redemptions_user_vouchers_user_voucher_id",
                        column: x => x.user_voucher_id,
                        principalTable: "user_vouchers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_voucher_redemptions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_voucher_redemptions_voucher_exchange_options_exchange_optio~",
                        column: x => x.exchange_option_id,
                        principalTable: "voucher_exchange_options",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "membership_tiers",
                columns: new[] { "id", "benefit_description", "code", "created_at", "is_active", "level", "min_lifetime_points", "name", "point_multiplier", "updated_at" },
                values: new object[] { new Guid("11111111-1111-1111-1111-111111111111"), "Hang mac dinh", "BRONZE", new DateTimeOffset(new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, 0, 0, "Bronze", 1.00m, null });

            migrationBuilder.InsertData(
                table: "membership_tiers",
                columns: new[] { "id", "benefit_description", "booking_discount_percent", "charging_discount_percent", "code", "created_at", "is_active", "level", "min_lifetime_points", "name", "point_multiplier", "updated_at" },
                values: new object[] { new Guid("22222222-2222-2222-2222-222222222222"), "Tich diem nhanh hon va giam nhe phi dich vu", 5m, 2m, "SILVER", new DateTimeOffset(new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, 1, 50000, "Silver", 1.10m, null });

            migrationBuilder.InsertData(
                table: "membership_tiers",
                columns: new[] { "id", "benefit_description", "booking_discount_percent", "charging_discount_percent", "code", "created_at", "is_active", "level", "min_lifetime_points", "name", "point_multiplier", "priority_booking", "updated_at" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333333"), "Nhan diem x1.25, uu tien booking va giam phi tot hon", 10m, 5m, "GOLD", new DateTimeOffset(new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, 2, 200000, "Gold", 1.25m, true, null },
                    { new Guid("44444444-4444-4444-4444-444444444444"), "Hang cao nhat voi uu dai diem, sac va booking", 15m, 8m, "PLATINUM", new DateTimeOffset(new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, 3, 500000, "Platinum", 1.50m, true, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_invoices_user_voucher_id",
                table: "invoices",
                column: "user_voucher_id");

            migrationBuilder.CreateIndex(
                name: "IX_membership_tiers_code",
                table: "membership_tiers",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_membership_tiers_level",
                table: "membership_tiers",
                column: "level",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_point_transactions_membership_id",
                table: "point_transactions",
                column: "membership_id");

            migrationBuilder.CreateIndex(
                name: "IX_point_transactions_source_type_source_id",
                table: "point_transactions",
                columns: new[] { "source_type", "source_id" });

            migrationBuilder.CreateIndex(
                name: "IX_point_transactions_user_id_created_at",
                table: "point_transactions",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_user_memberships_tier_id",
                table: "user_memberships",
                column: "tier_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_memberships_user_id",
                table: "user_memberships",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_invoice_id",
                table: "user_vouchers",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_user_id_status",
                table: "user_vouchers",
                columns: new[] { "user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_voucher_code",
                table: "user_vouchers",
                column: "voucher_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_voucher_template_id",
                table: "user_vouchers",
                column: "voucher_template_id");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_exchange_options_is_active",
                table: "voucher_exchange_options",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_exchange_options_required_tier_id",
                table: "voucher_exchange_options",
                column: "required_tier_id");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_exchange_options_voucher_template_id",
                table: "voucher_exchange_options",
                column: "voucher_template_id");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_redemptions_exchange_option_id",
                table: "voucher_redemptions",
                column: "exchange_option_id");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_redemptions_user_id_redeemed_at",
                table: "voucher_redemptions",
                columns: new[] { "user_id", "redeemed_at" });

            migrationBuilder.CreateIndex(
                name: "IX_voucher_redemptions_user_voucher_id",
                table: "voucher_redemptions",
                column: "user_voucher_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_voucher_templates_code",
                table: "voucher_templates",
                column: "code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_invoices_user_vouchers_user_voucher_id",
                table: "invoices",
                column: "user_voucher_id",
                principalTable: "user_vouchers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_invoices_user_vouchers_user_voucher_id",
                table: "invoices");

            migrationBuilder.DropTable(
                name: "point_transactions");

            migrationBuilder.DropTable(
                name: "voucher_redemptions");

            migrationBuilder.DropTable(
                name: "user_memberships");

            migrationBuilder.DropTable(
                name: "user_vouchers");

            migrationBuilder.DropTable(
                name: "voucher_exchange_options");

            migrationBuilder.DropTable(
                name: "membership_tiers");

            migrationBuilder.DropTable(
                name: "voucher_templates");

            migrationBuilder.DropIndex(
                name: "IX_invoices_user_voucher_id",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "discount_amount",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "original_amount",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "user_voucher_id",
                table: "invoices");
        }
    }
}
