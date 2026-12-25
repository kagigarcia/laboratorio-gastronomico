using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Ajustes",
                columns: table => new
                {
                    Chave = table.Column<string>(type: "TEXT", nullable: false),
                    Valor = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ajustes", x => x.Chave);
                });

            migrationBuilder.CreateTable(
                name: "Atividades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Data = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Descricao = table.Column<string>(type: "TEXT", nullable: false),
                    Supervisao = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Atividades", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ensaios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    Familia = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Data = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Processo = table.Column<string>(type: "TEXT", nullable: false),
                    PesoFinalG = table.Column<int>(type: "INTEGER", nullable: true),
                    Ph = table.Column<double>(type: "REAL", nullable: true),
                    Umidade = table.Column<double>(type: "REAL", nullable: true),
                    AtividadeAgua = table.Column<double>(type: "REAL", nullable: true),
                    Sensorial = table.Column<string>(type: "TEXT", nullable: true),
                    Ajustes = table.Column<string>(type: "TEXT", nullable: true),
                    Alergenicos = table.Column<string>(type: "TEXT", nullable: true),
                    Fotos = table.Column<string>(type: "TEXT", nullable: true),
                    Responsavel = table.Column<string>(type: "TEXT", nullable: false),
                    Resultado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ensaios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Entregas",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Evidencia = table.Column<string>(type: "TEXT", nullable: true),
                    Observacao = table.Column<string>(type: "TEXT", nullable: true),
                    ConcluidaEm = table.Column<DateOnly>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entregas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Estudantes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    Turma = table.Column<string>(type: "TEXT", nullable: true),
                    Bolsista = table.Column<bool>(type: "INTEGER", nullable: false),
                    Autorizacao = table.Column<string>(type: "TEXT", nullable: true),
                    NotaAntes = table.Column<double>(type: "REAL", nullable: true),
                    NotaDepois = table.Column<double>(type: "REAL", nullable: true),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Estudantes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ofertantes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", nullable: true),
                    Contato = table.Column<string>(type: "TEXT", nullable: true),
                    Tipo = table.Column<string>(type: "TEXT", nullable: true),
                    Local = table.Column<string>(type: "TEXT", nullable: true),
                    AnuenciaEm = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    AnuenciaEvidencia = table.Column<string>(type: "TEXT", nullable: true),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false),
                    Ativo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ofertantes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Oficinas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Titulo = table.Column<string>(type: "TEXT", nullable: false),
                    Descricao = table.Column<string>(type: "TEXT", nullable: true),
                    Data = table.Column<long>(type: "INTEGER", nullable: true),
                    Local = table.Column<string>(type: "TEXT", nullable: true),
                    Vagas = table.Column<int>(type: "INTEGER", nullable: true),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Oficinas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Publicacoes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Mes = table.Column<string>(type: "TEXT", nullable: false),
                    PublicadaEm = table.Column<long>(type: "INTEGER", nullable: false),
                    MassaG = table.Column<int>(type: "INTEGER", nullable: false),
                    Operacoes = table.Column<int>(type: "INTEGER", nullable: false),
                    Pessoas = table.Column<int>(type: "INTEGER", nullable: false),
                    Oficinas = table.Column<int>(type: "INTEGER", nullable: false),
                    Rodadas = table.Column<int>(type: "INTEGER", nullable: false),
                    Prototipos = table.Column<int>(type: "INTEGER", nullable: false),
                    Estudantes = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Publicacoes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Receptores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    Contato = table.Column<string>(type: "TEXT", nullable: true),
                    Capacidade = table.Column<string>(type: "TEXT", nullable: true),
                    RtNome = table.Column<string>(type: "TEXT", nullable: true),
                    RtRegistro = table.Column<string>(type: "TEXT", nullable: true),
                    AnuenciaEm = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    AnuenciaEvidencia = table.Column<string>(type: "TEXT", nullable: true),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false),
                    Ativo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Receptores", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Relatorios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false),
                    De = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Ate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Bolsista = table.Column<string>(type: "TEXT", nullable: true),
                    Resumo = table.Column<string>(type: "TEXT", nullable: true),
                    Dificuldades = table.Column<string>(type: "TEXT", nullable: true),
                    Proximos = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Relatorios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Prototipos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EnsaioId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    Porcoes = table.Column<int>(type: "INTEGER", nullable: true),
                    ModoPreparo = table.Column<string>(type: "TEXT", nullable: true),
                    PontosControle = table.Column<string>(type: "TEXT", nullable: true),
                    Alergenicos = table.Column<string>(type: "TEXT", nullable: true),
                    Armazenamento = table.Column<string>(type: "TEXT", nullable: true),
                    CustoCentavos = table.Column<int>(type: "INTEGER", nullable: true),
                    Procedimento = table.Column<string>(type: "TEXT", nullable: true),
                    Limitacoes = table.Column<string>(type: "TEXT", nullable: true),
                    Embalagem = table.Column<string>(type: "TEXT", nullable: true),
                    Uso = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Validacao = table.Column<string>(type: "TEXT", nullable: true),
                    Responsavel = table.Column<string>(type: "TEXT", nullable: true),
                    Publicado = table.Column<bool>(type: "INTEGER", nullable: false),
                    CriadoEm = table.Column<DateOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prototipos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Prototipos_Ensaios_EnsaioId",
                        column: x => x.EnsaioId,
                        principalTable: "Ensaios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AtividadeEstudante",
                columns: table => new
                {
                    AtividadesId = table.Column<int>(type: "INTEGER", nullable: false),
                    EstudantesId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AtividadeEstudante", x => new { x.AtividadesId, x.EstudantesId });
                    table.ForeignKey(
                        name: "FK_AtividadeEstudante_Atividades_AtividadesId",
                        column: x => x.AtividadesId,
                        principalTable: "Atividades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AtividadeEstudante_Estudantes_EstudantesId",
                        column: x => x.EstudantesId,
                        principalTable: "Estudantes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Ofertas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Acompanhamento = table.Column<string>(type: "TEXT", nullable: false),
                    Alimento = table.Column<string>(type: "TEXT", nullable: false),
                    QuantidadeG = table.Column<int>(type: "INTEGER", nullable: false),
                    RetirarAte = table.Column<long>(type: "INTEGER", nullable: false),
                    Condicao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Local = table.Column<string>(type: "TEXT", nullable: true),
                    Nome = table.Column<string>(type: "TEXT", nullable: true),
                    Contato = table.Column<string>(type: "TEXT", nullable: true),
                    ConsentimentoEm = table.Column<long>(type: "INTEGER", nullable: false),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "TEXT", nullable: true),
                    OfertanteId = table.Column<int>(type: "INTEGER", nullable: true),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false),
                    CriadaEm = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ofertas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ofertas_Ofertantes_OfertanteId",
                        column: x => x.OfertanteId,
                        principalTable: "Ofertantes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Inscricoes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OficinaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    ChaveNome = table.Column<string>(type: "TEXT", nullable: false),
                    Contato = table.Column<string>(type: "TEXT", nullable: true),
                    Menor = table.Column<bool>(type: "INTEGER", nullable: false),
                    Responsavel = table.Column<string>(type: "TEXT", nullable: true),
                    ConsentimentoEm = table.Column<long>(type: "INTEGER", nullable: false),
                    Presente = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inscricoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Inscricoes_Oficinas_OficinaId",
                        column: x => x.OficinaId,
                        principalTable: "Oficinas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    SenhaHash = table.Column<string>(type: "TEXT", nullable: false),
                    Perfil = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ReceptorId = table.Column<int>(type: "INTEGER", nullable: true),
                    Ativo = table.Column<bool>(type: "INTEGER", nullable: false),
                    Selo = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usuarios_Receptores_ReceptorId",
                        column: x => x.ReceptorId,
                        principalTable: "Receptores",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Auditoria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Quando = table.Column<long>(type: "INTEGER", nullable: false),
                    UsuarioId = table.Column<int>(type: "INTEGER", nullable: true),
                    Acao = table.Column<string>(type: "TEXT", nullable: false),
                    Alvo = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Auditoria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Auditoria_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Lotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OfertaId = table.Column<int>(type: "INTEGER", nullable: false),
                    OfertanteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Alimento = table.Column<string>(type: "TEXT", nullable: false),
                    RecebidoEm = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    RecebidoG = table.Column<int>(type: "INTEGER", nullable: false),
                    Criterios = table.Column<string>(type: "TEXT", nullable: false),
                    AprovadoG = table.Column<int>(type: "INTEGER", nullable: true),
                    RecusadoG = table.Column<int>(type: "INTEGER", nullable: true),
                    MotivoRecusa = table.Column<string>(type: "TEXT", nullable: true),
                    DestinoRecusa = table.Column<string>(type: "TEXT", nullable: true),
                    Destino = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    PontoRetirada = table.Column<string>(type: "TEXT", nullable: true),
                    RetirarAte = table.Column<long>(type: "INTEGER", nullable: true),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ReceptorId = table.Column<int>(type: "INTEGER", nullable: true),
                    EntregueG = table.Column<int>(type: "INTEGER", nullable: true),
                    Divergencia = table.Column<string>(type: "TEXT", nullable: true),
                    Comprovante = table.Column<string>(type: "TEXT", nullable: true),
                    ConfirmadoEm = table.Column<long>(type: "INTEGER", nullable: true),
                    Observacao = table.Column<string>(type: "TEXT", nullable: true),
                    TriadoPorId = table.Column<int>(type: "INTEGER", nullable: true),
                    TriadoEm = table.Column<long>(type: "INTEGER", nullable: true),
                    Simulado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lotes", x => x.Id);
                    table.CheckConstraint("CK_Lote_Entregue", "EntregueG IS NULL OR EntregueG <= AprovadoG");
                    table.CheckConstraint("CK_Lote_Recebido", "RecebidoG > 0");
                    table.CheckConstraint("CK_Lote_Soma", "AprovadoG IS NULL OR AprovadoG + RecusadoG = RecebidoG");
                    table.ForeignKey(
                        name: "FK_Lotes_Ofertantes_OfertanteId",
                        column: x => x.OfertanteId,
                        principalTable: "Ofertantes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Lotes_Ofertas_OfertaId",
                        column: x => x.OfertaId,
                        principalTable: "Ofertas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Lotes_Receptores_ReceptorId",
                        column: x => x.ReceptorId,
                        principalTable: "Receptores",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Lotes_Usuarios_TriadoPorId",
                        column: x => x.TriadoPorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Ingredientes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EnsaioId = table.Column<int>(type: "INTEGER", nullable: false),
                    LoteId = table.Column<int>(type: "INTEGER", nullable: true),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    BrutoG = table.Column<int>(type: "INTEGER", nullable: false),
                    LiquidoG = table.Column<int>(type: "INTEGER", nullable: false),
                    ProntoG = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ingredientes", x => x.Id);
                    table.CheckConstraint("CK_Ingrediente_Liquido", "LiquidoG > 0 AND LiquidoG <= BrutoG");
                    table.ForeignKey(
                        name: "FK_Ingredientes_Ensaios_EnsaioId",
                        column: x => x.EnsaioId,
                        principalTable: "Ensaios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Ingredientes_Lotes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AtividadeEstudante_EstudantesId",
                table: "AtividadeEstudante",
                column: "EstudantesId");

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_UsuarioId",
                table: "Auditoria",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredientes_EnsaioId",
                table: "Ingredientes",
                column: "EnsaioId");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredientes_LoteId",
                table: "Ingredientes",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_Inscricoes_OficinaId_ChaveNome",
                table: "Inscricoes",
                columns: new[] { "OficinaId", "ChaveNome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_OfertaId",
                table: "Lotes",
                column: "OfertaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_OfertanteId",
                table: "Lotes",
                column: "OfertanteId");

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_ReceptorId",
                table: "Lotes",
                column: "ReceptorId");

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_TriadoPorId",
                table: "Lotes",
                column: "TriadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Ofertas_Acompanhamento",
                table: "Ofertas",
                column: "Acompanhamento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ofertas_OfertanteId",
                table: "Ofertas",
                column: "OfertanteId");

            migrationBuilder.CreateIndex(
                name: "IX_Prototipos_EnsaioId",
                table: "Prototipos",
                column: "EnsaioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Publicacoes_Mes",
                table: "Publicacoes",
                column: "Mes",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_ReceptorId",
                table: "Usuarios",
                column: "ReceptorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ajustes");

            migrationBuilder.DropTable(
                name: "AtividadeEstudante");

            migrationBuilder.DropTable(
                name: "Auditoria");

            migrationBuilder.DropTable(
                name: "Entregas");

            migrationBuilder.DropTable(
                name: "Ingredientes");

            migrationBuilder.DropTable(
                name: "Inscricoes");

            migrationBuilder.DropTable(
                name: "Prototipos");

            migrationBuilder.DropTable(
                name: "Publicacoes");

            migrationBuilder.DropTable(
                name: "Relatorios");

            migrationBuilder.DropTable(
                name: "Atividades");

            migrationBuilder.DropTable(
                name: "Estudantes");

            migrationBuilder.DropTable(
                name: "Lotes");

            migrationBuilder.DropTable(
                name: "Oficinas");

            migrationBuilder.DropTable(
                name: "Ensaios");

            migrationBuilder.DropTable(
                name: "Ofertas");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "Ofertantes");

            migrationBuilder.DropTable(
                name: "Receptores");
        }
    }
}
