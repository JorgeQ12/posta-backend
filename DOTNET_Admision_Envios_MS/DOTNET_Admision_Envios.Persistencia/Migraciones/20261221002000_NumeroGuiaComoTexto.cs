using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DOTNET_Admision_Envios.Persistencia.Migraciones;

public partial class NumeroGuiaComoTexto : Migration
{
    private const string RelacionCobro = "FK_DetalleCobro_Guias_NumeroGuia";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: RelacionCobro, table: "DetalleCobro", schema: "admision");

        foreach (var tabla in new[] { "Guias", "DetalleCobro" })
        {
            migrationBuilder.AlterColumn<string>(
                name: "NumeroGuia",
                schema: "admision",
                table: tabla,
                type: "character varying(19)",
                maxLength: 19,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");
        }

        VincularCobro(migrationBuilder);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: RelacionCobro, table: "DetalleCobro", schema: "admision");

        // PostgreSQL exige una conversión explícita para volver de texto a bigint.
        migrationBuilder.Sql("""
            ALTER TABLE admision."Guias" ALTER COLUMN "NumeroGuia" TYPE bigint USING "NumeroGuia"::bigint;
            ALTER TABLE admision."DetalleCobro" ALTER COLUMN "NumeroGuia" TYPE bigint USING "NumeroGuia"::bigint;
            """);

        VincularCobro(migrationBuilder);
    }

    private static void VincularCobro(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddForeignKey(
            name: RelacionCobro,
            schema: "admision",
            table: "DetalleCobro",
            column: "NumeroGuia",
            principalSchema: "admision",
            principalTable: "Guias",
            principalColumn: "NumeroGuia",
            onDelete: ReferentialAction.Cascade);
}
