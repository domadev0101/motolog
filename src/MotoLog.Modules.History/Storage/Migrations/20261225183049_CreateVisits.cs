using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MotoLog.Modules.History.Storage.Migrations;

/// <inheritdoc />
internal partial class CreateVisits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "History_Visits",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                OdometerReading = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_History_Visits", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "History_Jobs",
            columns: table => new
            {
                Position = table.Column<int>(type: "INTEGER", nullable: false),
                VisitId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                Kind = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_History_Jobs", x => new { x.VisitId, x.Position });
                table.ForeignKey(
                    name: "FK_History_Jobs_History_Visits_VisitId",
                    column: x => x.VisitId,
                    principalTable: "History_Visits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "History_Jobs");

        migrationBuilder.DropTable(
            name: "History_Visits");
    }
}
