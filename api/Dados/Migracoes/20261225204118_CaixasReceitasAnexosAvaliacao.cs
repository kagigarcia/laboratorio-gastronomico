using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class CaixasReceitasAnexosAvaliacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lotes_OfertaId",
                table: "Lotes");

            migrationBuilder.AddColumn<string>(
                name: "AvaliacaoCodigo",
                table: "Oficinas",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Produtos",
                table: "Ofertas",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.CreateTable(
                name: "Anexos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Alvo = table.Column<string>(type: "TEXT", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    Formato = table.Column<string>(type: "TEXT", nullable: false),
                    Tamanho = table.Column<int>(type: "INTEGER", nullable: false),
                    Conteudo = table.Column<byte[]>(type: "BLOB", nullable: false),
                    EnviadoEm = table.Column<long>(type: "INTEGER", nullable: false),
                    EnviadoPorId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Anexos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Anexos_Usuarios_EnviadoPorId",
                        column: x => x.EnviadoPorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Avaliacoes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OficinaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Momento = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Certas = table.Column<string>(type: "TEXT", nullable: false),
                    Preparo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Comentario = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Avaliacoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Avaliacoes_Oficinas_OficinaId",
                        column: x => x.OficinaId,
                        principalTable: "Oficinas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Receitas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Titulo = table.Column<string>(type: "TEXT", nullable: false),
                    Categoria = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Alimento = table.Column<string>(type: "TEXT", nullable: true),
                    Porcoes = table.Column<int>(type: "INTEGER", nullable: true),
                    Minutos = table.Column<int>(type: "INTEGER", nullable: true),
                    Ingredientes = table.Column<string>(type: "TEXT", nullable: true),
                    Preparo = table.Column<string>(type: "TEXT", nullable: false),
                    Aproveita = table.Column<string>(type: "TEXT", nullable: true),
                    Alergenicos = table.Column<string>(type: "TEXT", nullable: true),
                    Guardar = table.Column<string>(type: "TEXT", nullable: true),
                    Autor = table.Column<string>(type: "TEXT", nullable: true),
                    PeloSite = table.Column<bool>(type: "INTEGER", nullable: false),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false),
                    CriadaEm = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Receitas", x => x.Id);
                });

            // Cada oficina que já existe ganha um código próprio, para o índice único aceitar.
            migrationBuilder.Sql("UPDATE Oficinas SET AvaliacaoCodigo = hex(randomblob(6));");

            migrationBuilder.CreateIndex(
                name: "IX_Oficinas_AvaliacaoCodigo",
                table: "Oficinas",
                column: "AvaliacaoCodigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_OfertaId",
                table: "Lotes",
                column: "OfertaId");

            migrationBuilder.CreateIndex(
                name: "IX_Anexos_EnviadoPorId",
                table: "Anexos",
                column: "EnviadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Anexos_Tipo_Alvo",
                table: "Anexos",
                columns: new[] { "Tipo", "Alvo" });

            migrationBuilder.CreateIndex(
                name: "IX_Avaliacoes_OficinaId",
                table: "Avaliacoes",
                column: "OficinaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Anexos");

            migrationBuilder.DropTable(
                name: "Avaliacoes");

            migrationBuilder.DropTable(
                name: "Receitas");

            migrationBuilder.DropIndex(
                name: "IX_Oficinas_AvaliacaoCodigo",
                table: "Oficinas");

            migrationBuilder.DropIndex(
                name: "IX_Lotes_OfertaId",
                table: "Lotes");

            migrationBuilder.DropColumn(
                name: "AvaliacaoCodigo",
                table: "Oficinas");

            migrationBuilder.DropColumn(
                name: "Produtos",
                table: "Ofertas");

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_OfertaId",
                table: "Lotes",
                column: "OfertaId",
                unique: true);
        }
    }
}
