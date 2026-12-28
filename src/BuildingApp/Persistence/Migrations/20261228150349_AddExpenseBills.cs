using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228150349_AddExpenseBills : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Bill",
            table: "Expenses",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Bill",
            table: "Expenses");
    }
}
