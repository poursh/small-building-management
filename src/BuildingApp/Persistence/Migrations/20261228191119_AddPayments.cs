using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228191119_AddPayments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Payments",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UnitId = table.Column<int>(type: "INTEGER", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                HoldingId = table.Column<int>(type: "INTEGER", nullable: true),
                PersonId = table.Column<string>(type: "TEXT", nullable: true),
                AsOwner = table.Column<bool>(type: "INTEGER", nullable: false),
                Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Amount = table.Column<long>(type: "INTEGER", nullable: false),
                Description = table.Column<string>(type: "TEXT", nullable: true),
                Token = table.Column<Guid>(type: "TEXT", nullable: false),
                CancelledOn = table.Column<DateOnly>(type: "TEXT", nullable: true),
                ReplacesId = table.Column<int>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payments", x => x.Id);
                table.CheckConstraint("CK_Payments_Amount", "\"Amount\" > 0");
                table.CheckConstraint("CK_Payments_Payer", "(\"HoldingId\" IS NULL) = (\"PersonId\" IS NOT NULL) AND (\"HoldingId\" IS NOT NULL OR \"CancelledOn\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_Payments_Holdings_HoldingId",
                    column: x => x.HoldingId,
                    principalTable: "Holdings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Payments_Payments_ReplacesId",
                    column: x => x.ReplacesId,
                    principalTable: "Payments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Payments_People_PersonId",
                    column: x => x.PersonId,
                    principalTable: "People",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Payments_Units_UnitId",
                    column: x => x.UnitId,
                    principalTable: "Units",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Payments_HoldingId",
            table: "Payments",
            column: "HoldingId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_PersonId",
            table: "Payments",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_ReplacesId",
            table: "Payments",
            column: "ReplacesId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Payments_Token",
            table: "Payments",
            column: "Token",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Payments_UnitId",
            table: "Payments",
            column: "UnitId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Payments");
    }
}
