using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DOTNET_Admision_Envios.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class InicialAdmision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "admision");

            migrationBuilder.CreateTable(
                name: "Ciudades",
                schema: "admision",
                columns: table => new
                {
                    IdCiudad = table.Column<string>(type: "text", nullable: false),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ciudades", x => x.IdCiudad);
                });

            migrationBuilder.CreateTable(
                name: "Clientes",
                schema: "admision",
                columns: table => new
                {
                    IdCliente = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TipoDocumento = table.Column<string>(type: "text", nullable: false),
                    Documento = table.Column<string>(type: "text", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.IdCliente);
                });

            migrationBuilder.CreateTable(
                name: "Consecutivos",
                schema: "admision",
                columns: table => new
                {
                    IdConsecutivo = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TipoDocumento = table.Column<string>(type: "text", nullable: false),
                    NumeroInicial = table.Column<long>(type: "bigint", nullable: false),
                    UltimoNumero = table.Column<long>(type: "bigint", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Consecutivos", x => x.IdConsecutivo);
                });

            migrationBuilder.CreateTable(
                name: "HistorialCliente",
                schema: "admision",
                columns: table => new
                {
                    IdHistorial = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdCliente = table.Column<long>(type: "bigint", nullable: false),
                    PrimerNombre = table.Column<string>(type: "text", nullable: false),
                    SegundoNombre = table.Column<string>(type: "text", nullable: true),
                    PrimerApellido = table.Column<string>(type: "text", nullable: false),
                    SegundoApellido = table.Column<string>(type: "text", nullable: true),
                    Telefono = table.Column<string>(type: "text", nullable: false),
                    IdCiudad = table.Column<string>(type: "text", nullable: false),
                    NombreCiudad = table.Column<string>(type: "text", nullable: false),
                    Direccion = table.Column<string>(type: "text", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialCliente", x => x.IdHistorial);
                    table.ForeignKey(
                        name: "FK_HistorialCliente_Ciudades_IdCiudad",
                        column: x => x.IdCiudad,
                        principalSchema: "admision",
                        principalTable: "Ciudades",
                        principalColumn: "IdCiudad",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HistorialCliente_Clientes_IdCliente",
                        column: x => x.IdCliente,
                        principalSchema: "admision",
                        principalTable: "Clientes",
                        principalColumn: "IdCliente",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Guias",
                schema: "admision",
                columns: table => new
                {
                    NumeroGuia = table.Column<long>(type: "bigint", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    IdUsuario = table.Column<Guid>(type: "uuid", nullable: false),
                    IdRemitente = table.Column<long>(type: "bigint", nullable: false),
                    IdDestinatario = table.Column<long>(type: "bigint", nullable: false),
                    Peso = table.Column<decimal>(type: "numeric", nullable: false),
                    Largo = table.Column<decimal>(type: "numeric", nullable: false),
                    Ancho = table.Column<decimal>(type: "numeric", nullable: false),
                    Alto = table.Column<decimal>(type: "numeric", nullable: false),
                    ValorDeclarado = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guias", x => x.NumeroGuia);
                    table.ForeignKey(
                        name: "FK_Guias_HistorialCliente_IdDestinatario",
                        column: x => x.IdDestinatario,
                        principalSchema: "admision",
                        principalTable: "HistorialCliente",
                        principalColumn: "IdHistorial",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Guias_HistorialCliente_IdRemitente",
                        column: x => x.IdRemitente,
                        principalSchema: "admision",
                        principalTable: "HistorialCliente",
                        principalColumn: "IdHistorial",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DetalleCobro",
                schema: "admision",
                columns: table => new
                {
                    NumeroGuia = table.Column<long>(type: "bigint", nullable: false),
                    IdTarifa = table.Column<int>(type: "integer", nullable: false),
                    PrecioBase = table.Column<decimal>(type: "numeric", nullable: false),
                    KilosBase = table.Column<decimal>(type: "numeric", nullable: false),
                    PrecioKiloExtra = table.Column<decimal>(type: "numeric", nullable: false),
                    Flete = table.Column<decimal>(type: "numeric", nullable: false),
                    TasaRecargo = table.Column<decimal>(type: "numeric", nullable: false),
                    Recargo = table.Column<decimal>(type: "numeric", nullable: false),
                    Subtotal = table.Column<decimal>(type: "numeric", nullable: false),
                    PorcentajeIva = table.Column<decimal>(type: "numeric", nullable: false),
                    Iva = table.Column<decimal>(type: "numeric", nullable: false),
                    Total = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DetalleCobro", x => x.NumeroGuia);
                    table.ForeignKey(
                        name: "FK_DetalleCobro_Guias_NumeroGuia",
                        column: x => x.NumeroGuia,
                        principalSchema: "admision",
                        principalTable: "Guias",
                        principalColumn: "NumeroGuia",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_TipoDocumento_Documento",
                schema: "admision",
                table: "Clientes",
                columns: new[] { "TipoDocumento", "Documento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Consecutivos_TipoDocumento",
                schema: "admision",
                table: "Consecutivos",
                column: "TipoDocumento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Guias_IdDestinatario",
                schema: "admision",
                table: "Guias",
                column: "IdDestinatario");

            migrationBuilder.CreateIndex(
                name: "IX_Guias_IdRemitente",
                schema: "admision",
                table: "Guias",
                column: "IdRemitente");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialCliente_IdCiudad",
                schema: "admision",
                table: "HistorialCliente",
                column: "IdCiudad");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialCliente_IdCliente",
                schema: "admision",
                table: "HistorialCliente",
                column: "IdCliente");

            migrationBuilder.Sql("""
                CREATE FUNCTION admision.actualizar_fechas() RETURNS trigger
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
                CREATE TRIGGER actualizar_fechas BEFORE UPDATE ON admision."Ciudades"
                    FOR EACH ROW EXECUTE FUNCTION admision.actualizar_fechas();
                CREATE TRIGGER actualizar_fechas BEFORE UPDATE ON admision."Consecutivos"
                    FOR EACH ROW EXECUTE FUNCTION admision.actualizar_fechas();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Consecutivos",
                schema: "admision");

            migrationBuilder.DropTable(
                name: "DetalleCobro",
                schema: "admision");

            migrationBuilder.DropTable(
                name: "Guias",
                schema: "admision");

            migrationBuilder.DropTable(
                name: "HistorialCliente",
                schema: "admision");

            migrationBuilder.DropTable(
                name: "Ciudades",
                schema: "admision");

            migrationBuilder.DropTable(
                name: "Clientes",
                schema: "admision");

            migrationBuilder.Sql("DROP FUNCTION admision.actualizar_fechas();");
        }
    }
}
