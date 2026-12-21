using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VictoryCenter.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddReportProgramOutcomes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReportProgramOutcomes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false),
                    EventsConductedCount = table.Column<int>(type: "int", nullable: true),
                    AvgDistressBefore = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    AvgDistressAfter = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    DistressChangePercent = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    NpsPromotersPercent = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    NpsPassivesPercent = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    NpsDetractorsPercent = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    NpsScore = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportProgramOutcomes", x => x.Id);
                    table.CheckConstraint("CK_ReportProgramOutcomes_SingletonId", "Id = 1");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReportProgramOutcomes");
        }
    }
}
