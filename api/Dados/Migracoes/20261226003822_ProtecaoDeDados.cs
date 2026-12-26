using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedeSolidaria.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class ProtecaoDeDados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SenhaProvisoria",
                table: "Usuarios",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "AutorizadoEm",
                table: "Receitas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VersaoAviso",
                table: "Receitas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "EncerradaEm",
                table: "Provas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AvaliacaoEncerradaEm",
                table: "Oficinas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VersaoAviso",
                table: "Ofertas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AutorizacaoOnde",
                table: "Integrantes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Responsavel",
                table: "Integrantes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "AutorizacaoEm",
                table: "Inscricoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContatoResponsavel",
                table: "Inscricoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ImagemAutorizada",
                table: "Inscricoes",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PeloSite",
                table: "Inscricoes",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VersaoAviso",
                table: "Inscricoes",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SenhaProvisoria",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "AutorizadoEm",
                table: "Receitas");

            migrationBuilder.DropColumn(
                name: "VersaoAviso",
                table: "Receitas");

            migrationBuilder.DropColumn(
                name: "EncerradaEm",
                table: "Provas");

            migrationBuilder.DropColumn(
                name: "AvaliacaoEncerradaEm",
                table: "Oficinas");

            migrationBuilder.DropColumn(
                name: "VersaoAviso",
                table: "Ofertas");

            migrationBuilder.DropColumn(
                name: "AutorizacaoOnde",
                table: "Integrantes");

            migrationBuilder.DropColumn(
                name: "Responsavel",
                table: "Integrantes");

            migrationBuilder.DropColumn(
                name: "AutorizacaoEm",
                table: "Inscricoes");

            migrationBuilder.DropColumn(
                name: "ContatoResponsavel",
                table: "Inscricoes");

            migrationBuilder.DropColumn(
                name: "ImagemAutorizada",
                table: "Inscricoes");

            migrationBuilder.DropColumn(
                name: "PeloSite",
                table: "Inscricoes");

            migrationBuilder.DropColumn(
                name: "VersaoAviso",
                table: "Inscricoes");
        }
    }
}
