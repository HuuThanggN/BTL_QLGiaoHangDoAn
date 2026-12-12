using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Baseline migration: 14 bảng và 17 khóa ngoại đã tồn tại sẵn trong SQL Server.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Baseline migration: không xóa các bảng đã tồn tại.
        }
    }
}
