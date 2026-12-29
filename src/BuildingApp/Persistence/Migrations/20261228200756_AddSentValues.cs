using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228200756_AddSentValues : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Sent",
            table: "Payments",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Sent",
            table: "Expenses",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SentFile",
            table: "Expenses",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Sent",
            table: "Payments");

        migrationBuilder.DropColumn(
            name: "Sent",
            table: "Expenses");

        migrationBuilder.DropColumn(
            name: "SentFile",
            table: "Expenses");
    }
}
