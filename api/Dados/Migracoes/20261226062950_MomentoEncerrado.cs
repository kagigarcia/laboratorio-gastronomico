using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class MomentoEncerrado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MomentoEncerrado",
                table: "Oficinas",
                type: "TEXT",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MomentoEncerrado",
                table: "Oficinas");
        }
    }
}
