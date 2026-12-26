using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class Pendencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EmPapel",
                table: "Ofertas",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AvisosAnteriores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Versao = table.Column<string>(type: "TEXT", nullable: false),
                    TrocadoEm = table.Column<long>(type: "INTEGER", nullable: false),
                    Conteudo = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvisosAnteriores", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pendencias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Titulo = table.Column<string>(type: "TEXT", nullable: false),
                    Detalhe = table.Column<string>(type: "TEXT", nullable: true),
                    QuemDecide = table.Column<string>(type: "TEXT", nullable: true),
                    Prazo = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Decisao = table.Column<string>(type: "TEXT", nullable: true),
                    Evidencia = table.Column<string>(type: "TEXT", nullable: true),
                    ResolvidaEm = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Trava = table.Column<bool>(type: "INTEGER", nullable: false),
                    NoAviso = table.Column<bool>(type: "INTEGER", nullable: false),
                    Revisao = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pendencias", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AvisosAnteriores_Versao",
                table: "AvisosAnteriores",
                column: "Versao",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AvisosAnteriores");

            migrationBuilder.DropTable(
                name: "Pendencias");

            migrationBuilder.DropColumn(
                name: "EmPapel",
                table: "Ofertas");
        }
    }
}
