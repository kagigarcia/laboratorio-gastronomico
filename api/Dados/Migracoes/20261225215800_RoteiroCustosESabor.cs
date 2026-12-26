using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class RoteiroCustosESabor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChaveOficial",
                table: "Usuarios",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Proponente",
                table: "Integrantes",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Licao",
                table: "Ensaios",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LicaoNoLivro",
                table: "Ensaios",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Autoavaliacoes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Rendimento = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    BoasPraticas = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Registro = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Aprendi = table.Column<string>(type: "TEXT", nullable: true),
                    Falta = table.Column<string>(type: "TEXT", nullable: true),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Autoavaliacoes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Custos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Data = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Categoria = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Descricao = table.Column<string>(type: "TEXT", nullable: false),
                    ValorCentavos = table.Column<int>(type: "INTEGER", nullable: false),
                    Origem = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Custos", x => x.Id);
                    table.CheckConstraint("CK_Custo_Valor", "ValorCentavos > 0");
                });

            migrationBuilder.CreateTable(
                name: "Paradas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ordem = table.Column<int>(type: "INTEGER", nullable: false),
                    Ingrediente = table.Column<string>(type: "TEXT", nullable: false),
                    Regiao = table.Column<string>(type: "TEXT", nullable: false),
                    OndeProduz = table.Column<string>(type: "TEXT", nullable: false),
                    NaCozinha = table.Column<string>(type: "TEXT", nullable: false),
                    Familia = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Tecnica = table.Column<string>(type: "TEXT", nullable: false),
                    Cultura = table.Column<string>(type: "TEXT", nullable: false),
                    Fontes = table.Column<string>(type: "TEXT", nullable: true),
                    CreditoFoto = table.Column<string>(type: "TEXT", nullable: true),
                    Pendencia = table.Column<string>(type: "TEXT", nullable: true),
                    Publicada = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Paradas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Provas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PrototipoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Data = table.Column<long>(type: "INTEGER", nullable: false),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Codigo = table.Column<string>(type: "TEXT", nullable: false),
                    Pessoas = table.Column<int>(type: "INTEGER", nullable: false),
                    LiberadoPor = table.Column<string>(type: "TEXT", nullable: false),
                    AprovacaoCep = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Provas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Provas_Prototipos_PrototipoId",
                        column: x => x.PrototipoId,
                        principalTable: "Prototipos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Riscos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Descricao = table.Column<string>(type: "TEXT", nullable: false),
                    Probabilidade = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Impacto = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Resposta = table.Column<string>(type: "TEXT", nullable: false),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    OQueFoiFeito = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Riscos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Notas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProvaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Aparencia = table.Column<int>(type: "INTEGER", nullable: false),
                    Aroma = table.Column<int>(type: "INTEGER", nullable: false),
                    Sabor = table.Column<int>(type: "INTEGER", nullable: false),
                    Textura = table.Column<int>(type: "INTEGER", nullable: false),
                    Geral = table.Column<int>(type: "INTEGER", nullable: false),
                    Comentario = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notas", x => x.Id);
                    table.CheckConstraint("CK_Nota_Escala", "Aparencia BETWEEN 1 AND 9 AND Aroma BETWEEN 1 AND 9 AND Sabor BETWEEN 1 AND 9 AND Textura BETWEEN 1 AND 9 AND Geral BETWEEN 1 AND 9");
                    table.ForeignKey(
                        name: "FK_Notas_Provas_ProvaId",
                        column: x => x.ProvaId,
                        principalTable: "Provas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_ChaveOficial",
                table: "Usuarios",
                column: "ChaveOficial",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notas_ProvaId",
                table: "Notas",
                column: "ProvaId");

            migrationBuilder.CreateIndex(
                name: "IX_Provas_Codigo",
                table: "Provas",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Provas_PrototipoId",
                table: "Provas",
                column: "PrototipoId");

            // Quem assina a proposta entra no cadastro e passa a ser editado como as outras pessoas. Quem já foi cadastrado só ganha a marca.
            migrationBuilder.Sql("UPDATE Integrantes SET Proponente = 1 WHERE Nome LIKE 'La_s Pagung Ribeiro' OR Nome LIKE 'Luana Evelyn Rosa de Sousa';");
            foreach (var (nome, busca) in new[] { ("Lais Pagung Ribeiro", "La_s Pagung Ribeiro"), ("Luana Evelyn Rosa de Sousa", "Luana Evelyn Rosa de Sousa") })
                migrationBuilder.Sql($"INSERT INTO Integrantes (Nome, Papel, Funcao, Publicado, Proponente) SELECT '{nome}', 'Docente', 'Proponente do projeto', 1, 1 WHERE NOT EXISTS (SELECT 1 FROM Integrantes WHERE Nome LIKE '{busca}');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Autoavaliacoes");

            migrationBuilder.DropTable(
                name: "Custos");

            migrationBuilder.DropTable(
                name: "Notas");

            migrationBuilder.DropTable(
                name: "Paradas");

            migrationBuilder.DropTable(
                name: "Riscos");

            migrationBuilder.DropTable(
                name: "Provas");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_ChaveOficial",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "ChaveOficial",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "Proponente",
                table: "Integrantes");

            migrationBuilder.DropColumn(
                name: "Licao",
                table: "Ensaios");

            migrationBuilder.DropColumn(
                name: "LicaoNoLivro",
                table: "Ensaios");
        }
    }
}
