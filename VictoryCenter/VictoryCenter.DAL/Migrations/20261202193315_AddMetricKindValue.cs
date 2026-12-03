using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VictoryCenter.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddMetricKindValue : Migration
    {
        private const string KindFromType = "CASE WHEN [Type] = 2 THEN 1 ELSE 0 END";
        private const string KindFromKindValueOrType = "COALESCE([KindValue], CASE WHEN [Type] = 2 THEN 1 ELSE 0 END)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing metrics keep KindValue = NULL, so their kind still comes from Type. Type already has a
            // default of 0 in the database (UpdateMainPage), which the model now records.
            migrationBuilder.AddColumn<int>(
                name: "KindValue",
                table: "Metrics",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                table: "Metrics",
                type: "int",
                nullable: false,
                computedColumnSql: KindFromKindValueOrType,
                stored: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldComputedColumnSql: KindFromType,
                oldStored: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Kind is computed from Type alone again, so Type has to match the kinds saved through KindValue.
            migrationBuilder.Sql(
                """
                UPDATE [Metrics]
                SET [Type] = CASE WHEN [Kind] = 1 THEN 2 ELSE 0 END
                WHERE CASE WHEN [Type] = 2 THEN 1 ELSE 0 END <> [Kind];
                """);

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                table: "Metrics",
                type: "int",
                nullable: false,
                computedColumnSql: KindFromType,
                stored: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldComputedColumnSql: KindFromKindValueOrType,
                oldStored: false);

            migrationBuilder.DropColumn(
                name: "KindValue",
                table: "Metrics");
        }
    }
}
