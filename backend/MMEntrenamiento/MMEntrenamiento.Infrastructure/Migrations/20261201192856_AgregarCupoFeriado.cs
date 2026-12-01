using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MMEntrenamiento.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCupoFeriado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CupoMaximo",
                table: "Turnos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CupoMaximo",
                table: "HorariosReducidos",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CupoMaximo",
                table: "Turnos");

            migrationBuilder.DropColumn(
                name: "CupoMaximo",
                table: "HorariosReducidos");
        }
    }
}
