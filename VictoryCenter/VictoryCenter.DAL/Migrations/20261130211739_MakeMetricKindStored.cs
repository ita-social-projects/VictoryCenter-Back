using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VictoryCenter.DAL.Migrations
{
    /// <inheritdoc />
    public partial class MakeMetricKindStored : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Type is no longer mapped but stays until #5095 so that the #4940 backend can be redeployed.
            // Its existing default of 0 lets this backend insert metrics without it.
            //
            // SQL Server cannot alter a computed column, so a new column takes over Kind's values and name.
            // Its default lets a redeployed #4940 backend, which never writes Kind, still insert metrics.
            migrationBuilder.AddColumn<int>(
                name: "StoredKind",
                table: "Metrics",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("UPDATE [Metrics] SET [StoredKind] = [Kind];");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Metrics");

            migrationBuilder.RenameColumn(
                name: "StoredKind",
                table: "Metrics",
                newName: "Kind");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Kind is computed from Type again, so Type has to match the kinds saved since Up.
            migrationBuilder.Sql(
                """
                UPDATE [Metrics]
                SET [Type] = CASE WHEN [Kind] = 1 THEN 2 ELSE 0 END
                WHERE CASE WHEN [Type] = 2 THEN 1 ELSE 0 END <> [Kind];
                """);

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Metrics");

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Metrics",
                type: "int",
                nullable: false,
                computedColumnSql: "CASE WHEN [Type] = 2 THEN 1 ELSE 0 END",
                stored: false);
        }
    }
}
