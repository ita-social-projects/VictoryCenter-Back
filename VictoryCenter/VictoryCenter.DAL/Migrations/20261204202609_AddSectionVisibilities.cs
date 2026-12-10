using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VictoryCenter.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddSectionVisibilities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SectionVisibilities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Section = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsHidden = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SectionVisibilities", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SectionVisibilities_Section",
                table: "SectionVisibilities",
                column: "Section",
                unique: true);

            migrationBuilder.Sql(@"
                INSERT INTO [SectionVisibilities] ([Section], [IsHidden], [CreatedAt])
                SELECT N'EventsAndNews', [IsEventsSectionHidden], SYSDATETIMEOFFSET()
                FROM [EventsIntroSections]
                WHERE [IsEventsSectionHidden] = 1;");

            migrationBuilder.DropColumn(
                name: "IsEventsSectionHidden",
                table: "EventsIntroSections");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsEventsSectionHidden",
                table: "EventsIntroSections",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(@"
                UPDATE [EventsIntroSections]
                SET [IsEventsSectionHidden] = 1
                WHERE EXISTS (
                    SELECT 1 FROM [SectionVisibilities]
                    WHERE [Section] = N'EventsAndNews' AND [IsHidden] = 1);");

            migrationBuilder.DropTable(
                name: "SectionVisibilities");
        }
    }
}
