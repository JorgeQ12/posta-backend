using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DOTNET_Tarifas_Envios.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class CrearTarifas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tarifas");

            migrationBuilder.CreateTable(
                name: "Tarifas",
                schema: "tarifas",
                columns: table => new
                {
                    IdTarifa = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'2', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PrecioBase = table.Column<decimal>(type: "numeric", nullable: false),
                    KilosBase = table.Column<decimal>(type: "numeric", nullable: false),
                    PrecioKiloExtra = table.Column<decimal>(type: "numeric", nullable: false),
                    VolumenMaximo = table.Column<decimal>(type: "numeric", nullable: false),
                    ValorMaximo = table.Column<decimal>(type: "numeric", nullable: false),
                    PorcentajeIva = table.Column<decimal>(type: "numeric", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tarifas", x => x.IdTarifa);
                    table.CheckConstraint("CK_Tarifas_Limites", " \"KilosBase\" > 0 AND \"VolumenMaximo\" > 0 AND \"ValorMaximo\" > 0 ");
                    table.CheckConstraint("CK_Tarifas_Precios", " \"PrecioBase\" >= 0 AND \"PrecioKiloExtra\" >= 0 AND \"PorcentajeIva\" >= 0 ");
                });

            migrationBuilder.CreateTable(
                name: "Recargos",
                schema: "tarifas",
                columns: table => new
                {
                    IdRecargo = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'6', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdTarifa = table.Column<int>(type: "integer", nullable: false),
                    Desde = table.Column<decimal>(type: "numeric", nullable: false),
                    Hasta = table.Column<decimal>(type: "numeric", nullable: false),
                    Tasa = table.Column<decimal>(type: "numeric", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recargos", x => x.IdRecargo);
                    table.CheckConstraint("CK_Recargos_Rango", " \"Desde\" >= 0 AND \"Hasta\" > \"Desde\" AND \"Tasa\" >= 0 ");
                    table.ForeignKey(
                        name: "FK_Recargos_Tarifas_IdTarifa",
                        column: x => x.IdTarifa,
                        principalSchema: "tarifas",
                        principalTable: "Tarifas",
                        principalColumn: "IdTarifa",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recargos_IdTarifa_Desde",
                schema: "tarifas",
                table: "Recargos",
                columns: new[] { "IdTarifa", "Desde" },
                unique: true);

            migrationBuilder.Sql("""
                CREATE FUNCTION tarifas."AuditarCambio"() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    NEW."FechaCreacion" := OLD."FechaCreacion";
                    NEW."FechaActualizacion" := OLD."FechaActualizacion";
                    IF NEW IS DISTINCT FROM OLD THEN
                        NEW."FechaActualizacion" := clock_timestamp();
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER "AuditarTarifa" BEFORE UPDATE ON tarifas."Tarifas"
                    FOR EACH ROW EXECUTE FUNCTION tarifas."AuditarCambio"();
                CREATE TRIGGER "AuditarRecargo" BEFORE UPDATE ON tarifas."Recargos"
                    FOR EACH ROW EXECUTE FUNCTION tarifas."AuditarCambio"();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Recargos",
                schema: "tarifas");

            migrationBuilder.DropTable(
                name: "Tarifas",
                schema: "tarifas");

            migrationBuilder.Sql("DROP FUNCTION tarifas.\"AuditarCambio\"();");
        }
    }
}
