using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Clientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TipoPessoa = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    NomeFantasia = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CpfCnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    Rg = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    RgOrgaoEmissor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    RgDataEmissao = table.Column<DateOnly>(type: "date", nullable: true),
                    CnhNumero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CnhCategoria = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    InscricaoEstadual = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DataNascimento = table.Column<DateOnly>(type: "date", nullable: true),
                    Sexo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    EstadoCivil = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Profissao = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Nacionalidade = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Naturalidade = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    NomeMae = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    NomePai = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Celular = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TelefoneFixo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TelefoneComercial = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Endereco_Cep = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    Endereco_Logradouro = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Endereco_Numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Endereco_Complemento = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Bairro = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Cidade = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Uf = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    ChavePix = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Observacoes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Ficha = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Clientes_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClienteDocumentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClienteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArquivoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClienteDocumentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClienteDocumentos_Arquivos_ArquivoId",
                        column: x => x.ArquivoId,
                        principalTable: "Arquivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClienteDocumentos_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClienteDocumentos_ArquivoId",
                table: "ClienteDocumentos",
                column: "ArquivoId");

            migrationBuilder.CreateIndex(
                name: "IX_ClienteDocumentos_ClienteId",
                table: "ClienteDocumentos",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_ClienteDocumentos_LojaId",
                table: "ClienteDocumentos",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_LojaId",
                table: "Clientes",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_LojaId_CpfCnpj",
                table: "Clientes",
                columns: new[] { "LojaId", "CpfCnpj" },
                unique: true,
                filter: "\"CpfCnpj\" IS NOT NULL AND \"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_LojaId_Nome",
                table: "Clientes",
                columns: new[] { "LojaId", "Nome" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClienteDocumentos");

            migrationBuilder.DropTable(
                name: "Clientes");
        }
    }
}
