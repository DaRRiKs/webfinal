using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarbonInventory.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmissionFactorSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "EmissionFactors",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "EmissionFactors"
                SET "Source" = 'Демонстрационные данные'
                WHERE ("Name", "Unit", "KgCo2ePerUnit", "Scope") IN (
                    ('Дизельное топливо', 'л', 2.687, 1),
                    ('Природный газ', 'м3', 2.02, 1),
                    ('Электроэнергия сети', 'кВт·ч', 0.636, 2),
                    ('Теплоэнергия', 'Гкал', 280, 2),
                    ('Авиаперелёты', 'пасс·км', 0.156, 3)
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                table: "EmissionFactors");
        }
    }
}
