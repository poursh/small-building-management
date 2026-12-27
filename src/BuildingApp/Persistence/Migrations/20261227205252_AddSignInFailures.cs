using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingApp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227205252_AddSignInFailures : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SignInFailures",
            columns: table => new
            {
                Phone = table.Column<string>(type: "TEXT", nullable: false),
                Count = table.Column<int>(type: "INTEGER", nullable: false),
                LockedUntil = table.Column<DateTime>(type: "TEXT", nullable: true),
                LastFailure = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SignInFailures", x => x.Phone);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SignInFailures");
    }
}
