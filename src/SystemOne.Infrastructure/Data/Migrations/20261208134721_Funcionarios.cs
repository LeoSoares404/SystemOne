using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Funcionarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Funcionarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Cpf = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    Rg = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    RgOrgaoEmissor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DataNascimento = table.Column<DateOnly>(type: "date", nullable: true),
                    Celular = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Endereco_Cep = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    Endereco_Logradouro = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Endereco_Numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Endereco_Complemento = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Bairro = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Cidade = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Endereco_Uf = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    Cargo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    DataAdmissao = table.Column<DateOnly>(type: "date", nullable: true),
                    DataDesligamento = table.Column<DateOnly>(type: "date", nullable: true),
                    Pis = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    CtpsNumero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CtpsSerie = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    SalarioFixo = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    TipoComissao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValorComissao = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    ChavePix = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Banco = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Agencia = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Conta = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Observacoes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Funcionarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Funcionarios_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeriasFuncionarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FuncionarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    Fim = table.Column<DateOnly>(type: "date", nullable: false),
                    Observacao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeriasFuncionarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeriasFuncionarios_Funcionarios_FuncionarioId",
                        column: x => x.FuncionarioId,
                        principalTable: "Funcionarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FuncionarioDocumentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FuncionarioId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_FuncionarioDocumentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FuncionarioDocumentos_Arquivos_ArquivoId",
                        column: x => x.ArquivoId,
                        principalTable: "Arquivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FuncionarioDocumentos_Funcionarios_FuncionarioId",
                        column: x => x.FuncionarioId,
                        principalTable: "Funcionarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeriasFuncionarios_FuncionarioId",
                table: "FeriasFuncionarios",
                column: "FuncionarioId");

            migrationBuilder.CreateIndex(
                name: "IX_FeriasFuncionarios_LojaId",
                table: "FeriasFuncionarios",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_FuncionarioDocumentos_ArquivoId",
                table: "FuncionarioDocumentos",
                column: "ArquivoId");

            migrationBuilder.CreateIndex(
                name: "IX_FuncionarioDocumentos_FuncionarioId",
                table: "FuncionarioDocumentos",
                column: "FuncionarioId");

            migrationBuilder.CreateIndex(
                name: "IX_FuncionarioDocumentos_LojaId",
                table: "FuncionarioDocumentos",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Funcionarios_LojaId",
                table: "Funcionarios",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Funcionarios_LojaId_Cpf",
                table: "Funcionarios",
                columns: new[] { "LojaId", "Cpf" },
                unique: true,
                filter: "\"Cpf\" IS NOT NULL AND \"Excluido\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeriasFuncionarios");

            migrationBuilder.DropTable(
                name: "FuncionarioDocumentos");

            migrationBuilder.DropTable(
                name: "Funcionarios");
        }
    }
}
