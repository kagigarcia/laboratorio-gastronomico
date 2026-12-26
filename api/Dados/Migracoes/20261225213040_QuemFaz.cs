using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class QuemFaz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Integrantes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    Papel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Funcao = table.Column<string>(type: "TEXT", nullable: true),
                    Sobre = table.Column<string>(type: "TEXT", nullable: true),
                    Link = table.Column<string>(type: "TEXT", nullable: true),
                    AutorizadoEm = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Publicado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Integrantes", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Integrantes");
        }
    }
}
