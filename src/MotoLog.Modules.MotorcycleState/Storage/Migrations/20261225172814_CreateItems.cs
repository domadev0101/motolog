using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MotoLog.Modules.MotorcycleState.Storage.Migrations;

/// <inheritdoc />
internal partial class CreateItems : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MotorcycleState_Items",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MotorcycleState_Items", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MotorcycleState_Items");
    }
}
