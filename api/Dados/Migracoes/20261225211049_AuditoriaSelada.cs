using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class AuditoriaSelada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Caderno",
                table: "Auditoria",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhe",
                table: "Auditoria",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Selo",
                table: "Auditoria",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            // O histórico só cresce: o próprio banco recusa alterar ou apagar um registro.
            // Uma migração futura que recrie a tabela Auditoria precisa criar estes gatilhos de novo.
            migrationBuilder.Sql("CREATE TRIGGER Auditoria_SemAlteracao BEFORE UPDATE ON Auditoria BEGIN SELECT RAISE(ABORT, 'O histórico não pode ser alterado.'); END;");
            migrationBuilder.Sql("CREATE TRIGGER Auditoria_SemExclusao BEFORE DELETE ON Auditoria BEGIN SELECT RAISE(ABORT, 'O histórico não pode ser apagado.'); END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER Auditoria_SemAlteracao;");
            migrationBuilder.Sql("DROP TRIGGER Auditoria_SemExclusao;");

            migrationBuilder.DropColumn(
                name: "Caderno",
                table: "Auditoria");

            migrationBuilder.DropColumn(
                name: "Detalhe",
                table: "Auditoria");

            migrationBuilder.DropColumn(
                name: "Selo",
                table: "Auditoria");
        }
    }
}
