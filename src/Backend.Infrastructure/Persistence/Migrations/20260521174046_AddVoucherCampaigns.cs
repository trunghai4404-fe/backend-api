using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVoucherCampaigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_vouchers_voucher_code",
                table: "user_vouchers");

            migrationBuilder.AddColumn<Guid>(
                name: "campaign_id",
                table: "user_vouchers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "voucher_campaigns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    voucher_template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    audience_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    audience_config_json = table.Column<string>(type: "text", nullable: true),
                    shared_voucher_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    use_shared_code = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    issued_from = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    expired_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    total_target_users = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    issued_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    skipped_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_campaigns", x => x.id);
                    table.ForeignKey(
                        name: "FK_voucher_campaigns_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_voucher_campaigns_voucher_templates_voucher_template_id",
                        column: x => x.voucher_template_id,
                        principalTable: "voucher_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_campaign_id",
                table: "user_vouchers",
                column: "campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_user_id_voucher_code",
                table: "user_vouchers",
                columns: new[] { "user_id", "voucher_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_voucher_code",
                table: "user_vouchers",
                column: "voucher_code");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_campaigns_created_by_user_id",
                table: "voucher_campaigns",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_campaigns_shared_voucher_code",
                table: "voucher_campaigns",
                column: "shared_voucher_code");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_campaigns_status_created_at",
                table: "voucher_campaigns",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_voucher_campaigns_voucher_template_id",
                table: "voucher_campaigns",
                column: "voucher_template_id");

            migrationBuilder.AddForeignKey(
                name: "FK_user_vouchers_voucher_campaigns_campaign_id",
                table: "user_vouchers",
                column: "campaign_id",
                principalTable: "voucher_campaigns",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_user_vouchers_voucher_campaigns_campaign_id",
                table: "user_vouchers");

            migrationBuilder.DropTable(
                name: "voucher_campaigns");

            migrationBuilder.DropIndex(
                name: "IX_user_vouchers_campaign_id",
                table: "user_vouchers");

            migrationBuilder.DropIndex(
                name: "IX_user_vouchers_user_id_voucher_code",
                table: "user_vouchers");

            migrationBuilder.DropIndex(
                name: "IX_user_vouchers_voucher_code",
                table: "user_vouchers");

            migrationBuilder.DropColumn(
                name: "campaign_id",
                table: "user_vouchers");

            migrationBuilder.CreateIndex(
                name: "IX_user_vouchers_voucher_code",
                table: "user_vouchers",
                column: "voucher_code",
                unique: true);
        }
    }
}
