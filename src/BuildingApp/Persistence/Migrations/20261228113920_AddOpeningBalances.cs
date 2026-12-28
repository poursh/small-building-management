using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228113920_AddOpeningBalances : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OpeningBalances",
            columns: table => new
            {
                HoldingId = table.Column<int>(type: "INTEGER", nullable: false),
                Amount = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OpeningBalances", x => x.HoldingId);
                table.CheckConstraint("CK_OpeningBalances_Amount", "\"Amount\" <> 0");
                table.ForeignKey(
                    name: "FK_OpeningBalances_Holdings_HoldingId",
                    column: x => x.HoldingId,
                    principalTable: "Holdings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OpeningBalances");
    }
}
