using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TRIOV2.Data.Migrations.AppMainDb
{
    /// <summary>
    /// 新增 SavedProgram 表（線框圖 18 已儲存的 Custom program）。
    /// 註：User.IsDeleted／DeletedAt／DeletedBy 由 DatabaseInitializer 以 ALTER TABLE 補上，
    /// 模型快照已包含這三欄，但本 Migration 不再新增，避免既有資料庫重複欄位。
    /// </summary>
    public partial class AddSavedProgram : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SavedProgram",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Slot = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SettingsJson = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    UpdatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedProgram", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SavedProgram_Slot",
                table: "SavedProgram",
                column: "Slot",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SavedProgram");
        }
    }
}
