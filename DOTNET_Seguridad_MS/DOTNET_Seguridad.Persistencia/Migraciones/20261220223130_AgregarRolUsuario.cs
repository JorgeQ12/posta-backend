using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DOTNET_Seguridad.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarRolUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Las cuentas existentes conservan el acceso que tenían antes de introducir roles.
            migrationBuilder.AddColumn<string>(
                name: "Rol",
                schema: "seguridad",
                table: "Usuarios",
                type: "text",
                nullable: false,
                defaultValue: "Operador");

            // Las altas posteriores deben indicar el rol, sin heredar privilegios.
            migrationBuilder.AlterColumn<string>(
                name: "Rol",
                schema: "seguridad",
                table: "Usuarios",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldDefaultValue: "Operador");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rol",
                schema: "seguridad",
                table: "Usuarios");
        }
    }
}
