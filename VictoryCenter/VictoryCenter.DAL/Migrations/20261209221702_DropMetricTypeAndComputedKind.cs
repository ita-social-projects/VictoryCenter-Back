using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VictoryCenter.DAL.Migrations
{
    /// <inheritdoc />
    public partial class DropMetricTypeAndComputedKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Kind is dropped first because its computed SQL uses Type.
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Metrics");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Metrics");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // KindValue is never null here, so Kind equals KindValue and Type only needs its default.
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Metrics",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Metrics",
                type: "int",
                nullable: false,
                computedColumnSql: "COALESCE([KindValue], CASE WHEN [Type] = 2 THEN 1 ELSE 0 END)",
                stored: false);
        }
    }
}
