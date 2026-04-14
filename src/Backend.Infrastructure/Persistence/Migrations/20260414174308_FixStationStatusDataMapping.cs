using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixStationStatusDataMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Chuyển đổi dữ liệu cũ từ '0', '1' sang chuỗi 'ACTIVE', 'INACTIVE'
            // Lưu ý: SQL này chạy trước khi thêm Constraint
            migrationBuilder.Sql("UPDATE stations SET status = 'ACTIVE' WHERE status = '0';");
            migrationBuilder.Sql("UPDATE stations SET status = 'INACTIVE' WHERE status = '1';");

            // 2. Đảm bảo không có giá trị nào khác ngoài enum (đề phòng data rác)
            migrationBuilder.Sql("UPDATE stations SET status = 'ACTIVE' WHERE status NOT IN ('ACTIVE', 'INACTIVE');");

            // 3. Thêm Check Constraint (Phần này EF Core có thể đã tự sinh dựa trên StationConfig tôi đã sửa)
            // Nếu trong file Up() đã có migrationBuilder.AddCheckConstraint thì bạn không cần thêm dòng dưới
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nếu cần quay lại (Rollback), chuyển chuỗi về lại dạng số
            migrationBuilder.Sql("UPDATE stations SET status = '0' WHERE status = 'ACTIVE';");
            migrationBuilder.Sql("UPDATE stations SET status = '1' WHERE status = 'INACTIVE';");
        }

    }
}
