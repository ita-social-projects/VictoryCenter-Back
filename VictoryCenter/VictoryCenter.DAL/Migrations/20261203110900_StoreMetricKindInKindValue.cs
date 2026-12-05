using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VictoryCenter.DAL.Migrations
{
    /// <inheritdoc />
    public partial class StoreMetricKindInKindValue : Migration
    {
        private const string ComputedKind = "COALESCE([KindValue], CASE WHEN [Type] = 2 THEN 1 ELSE 0 END)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Metric.Kind is now stored in KindValue. The computed Kind column and Type are no longer mapped but stay
            // until #5131, because the #5094 backend reads Kind (and Type) and writes KindValue.
            migrationBuilder.Sql("UPDATE [Metrics] SET [KindValue] = [Kind] WHERE [KindValue] IS NULL;");

            // SQL Server cannot alter a column that a computed column uses, so Kind is dropped and added back unchanged.
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Metrics");

            migrationBuilder.AlterColumn<int>(
                name: "KindValue",
                table: "Metrics",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            AddComputedKind(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Metrics");

            migrationBuilder.AlterColumn<int>(
                name: "KindValue",
                table: "Metrics",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            AddComputedKind(migrationBuilder);
        }

        private static void AddComputedKind(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Metrics",
                type: "int",
                nullable: false,
                computedColumnSql: ComputedKind,
                stored: false);
    }
}
