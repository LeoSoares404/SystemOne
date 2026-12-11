using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Empresas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ContasFinanceiras_LojaId_Nome",
                table: "ContasFinanceiras");

            migrationBuilder.AddColumn<Guid>(
                name: "EmpresaId",
                table: "Vendas",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EmpresaId",
                table: "Veiculos",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<List<Guid>>(
                name: "EmpresaIds",
                table: "UsuarioLojas",
                type: "uuid[]",
                nullable: false,
                defaultValueSql: "'{}'::uuid[]");

            migrationBuilder.AddColumn<Guid>(
                name: "EmpresaId",
                table: "Lancamentos",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EmpresaId",
                table: "ContasFinanceiras",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Empresas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    RazaoSocial = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    InscricaoEstadual = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Endereco_Cep = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    Endereco_Logradouro = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Endereco_Numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Endereco_Complemento = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Bairro = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Cidade = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Uf = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    Telefone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Principal = table.Column<bool>(type: "boolean", nullable: false),
                    Ativa = table.Column<bool>(type: "boolean", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empresas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_LojaId_EmpresaId_Tipo_Pago",
                table: "Lancamentos",
                columns: new[] { "LojaId", "EmpresaId", "Tipo", "Pago" });

            migrationBuilder.CreateIndex(
                name: "IX_ContasFinanceiras_LojaId_EmpresaId_Nome",
                table: "ContasFinanceiras",
                columns: new[] { "LojaId", "EmpresaId", "Nome" },
                unique: true,
                filter: "\"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Empresas_LojaId",
                table: "Empresas",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Empresas_LojaId_Cnpj",
                table: "Empresas",
                columns: new[] { "LojaId", "Cnpj" },
                unique: true,
                filter: "\"Excluido\" = false AND \"Cnpj\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Empresas");

            migrationBuilder.DropIndex(
                name: "IX_Lancamentos_LojaId_EmpresaId_Tipo_Pago",
                table: "Lancamentos");

            migrationBuilder.DropIndex(
                name: "IX_ContasFinanceiras_LojaId_EmpresaId_Nome",
                table: "ContasFinanceiras");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "Vendas");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "EmpresaIds",
                table: "UsuarioLojas");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "Lancamentos");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "ContasFinanceiras");

            migrationBuilder.CreateIndex(
                name: "IX_ContasFinanceiras_LojaId_Nome",
                table: "ContasFinanceiras",
                columns: new[] { "LojaId", "Nome" },
                unique: true,
                filter: "\"Excluido\" = false");
        }
    }
}
