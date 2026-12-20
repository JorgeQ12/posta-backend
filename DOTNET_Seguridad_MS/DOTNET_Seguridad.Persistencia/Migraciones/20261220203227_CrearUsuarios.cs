using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DOTNET_Seguridad.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class CrearUsuarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "seguridad");

            migrationBuilder.CreateTable(
                name: "Usuarios",
                schema: "seguridad",
                columns: table => new
                {
                    IdUsuario = table.Column<Guid>(type: "uuid", nullable: false),
                    Usuario = table.Column<string>(type: "text", nullable: false),
                    HashClave = table.Column<string>(type: "text", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.IdUsuario);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Usuario",
                schema: "seguridad",
                table: "Usuarios",
                column: "Usuario",
                unique: true);

            migrationBuilder.Sql("""
                CREATE FUNCTION seguridad.actualizar_fecha_usuario()
                RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    NEW."FechaCreacion" := OLD."FechaCreacion";
                    NEW."FechaActualizacion" := OLD."FechaActualizacion";
                    IF NEW IS DISTINCT FROM OLD THEN
                        NEW."FechaActualizacion" := clock_timestamp();
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER actualizar_fecha_usuario
                BEFORE UPDATE ON seguridad."Usuarios"
                FOR EACH ROW EXECUTE FUNCTION seguridad.actualizar_fecha_usuario();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Usuarios",
                schema: "seguridad");

            migrationBuilder.Sql("DROP FUNCTION seguridad.actualizar_fecha_usuario();");
        }
    }
}
