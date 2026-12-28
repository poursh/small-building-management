using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228131201_AddExpenseCorrections : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "CancelledOn",
            table: "Expenses",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ReplacesId",
            table: "Expenses",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_ReplacesId",
            table: "Expenses",
            column: "ReplacesId",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Expenses_Expenses_ReplacesId",
            table: "Expenses",
            column: "ReplacesId",
            principalTable: "Expenses",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Expenses_Expenses_ReplacesId",
            table: "Expenses");

        migrationBuilder.DropIndex(
            name: "IX_Expenses_ReplacesId",
            table: "Expenses");

        migrationBuilder.DropColumn(
            name: "CancelledOn",
            table: "Expenses");

        migrationBuilder.DropColumn(
            name: "ReplacesId",
            table: "Expenses");
    }
}
