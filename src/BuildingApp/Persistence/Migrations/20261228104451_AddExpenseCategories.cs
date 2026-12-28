using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228104451_AddExpenseCategories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExpenseCategories",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Key = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExpenseCategories", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseCategories_Key",
            table: "ExpenseCategories",
            column: "Key",
            unique: true);

        // The first categories. Written here, once: a restart adds nothing and brings back no old name.
        migrationBuilder.InsertData(
            table: "ExpenseCategories",
            columns: ["Name", "Key"],
            values: new object[,]
            {
                { "برق مشاعات", "برقمشاعات" },
                { "آب", "آب" },
                { "گاز", "گاز" },
                { "تلفن", "تلفن" },
                { "نظافت", "نظافت" },
                { "موتورخانه", "موتورخانه" },
                { "بیمه و سرویس آسانسور", "بیمهوسرویسآسانسور" },
                { "پمپ‌خانه", "پمپخانه" },
                { "روف گاردن", "روفگاردن" },
                { "لابی و محوطه", "لابیومحوطه" },
                { "چیلر", "چیلر" },
                { "سایر", "سایر" },
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExpenseCategories");
    }
}
