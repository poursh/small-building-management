using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228094135_AddTenantLeft : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "TenantLeft",
            table: "Holdings",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TenantLeft",
            table: "Holdings");
    }
}
