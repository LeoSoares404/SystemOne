using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Financeiro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContasFinanceiras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SaldoInicial = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Padrao = table.Column<bool>(type: "boolean", nullable: false),
                    Ativa = table.Column<bool>(type: "boolean", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContasFinanceiras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContasFinanceiras_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Lancamentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Categoria = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Favorecido = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Valor = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Vencimento = table.Column<DateOnly>(type: "date", nullable: false),
                    Pago = table.Column<bool>(type: "boolean", nullable: false),
                    DataPagamento = table.Column<DateOnly>(type: "date", nullable: true),
                    ValorPago = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    ContaFinanceiraId = table.Column<Guid>(type: "uuid", nullable: true),
                    Forma = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Observacao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Origem = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OrigemId = table.Column<Guid>(type: "uuid", nullable: true),
                    VendaId = table.Column<Guid>(type: "uuid", nullable: true),
                    VeiculoId = table.Column<Guid>(type: "uuid", nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lancamentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lancamentos_ContasFinanceiras_ContaFinanceiraId",
                        column: x => x.ContaFinanceiraId,
                        principalTable: "ContasFinanceiras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lancamentos_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContasFinanceiras_LojaId",
                table: "ContasFinanceiras",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_ContasFinanceiras_LojaId_Nome",
                table: "ContasFinanceiras",
                columns: new[] { "LojaId", "Nome" },
                unique: true,
                filter: "\"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_ContaFinanceiraId",
                table: "Lancamentos",
                column: "ContaFinanceiraId");

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_LojaId",
                table: "Lancamentos",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_LojaId_Origem_OrigemId",
                table: "Lancamentos",
                columns: new[] { "LojaId", "Origem", "OrigemId" },
                unique: true,
                filter: "\"OrigemId\" IS NOT NULL AND \"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_LojaId_Tipo_Pago_Vencimento",
                table: "Lancamentos",
                columns: new[] { "LojaId", "Tipo", "Pago", "Vencimento" });

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_VeiculoId",
                table: "Lancamentos",
                column: "VeiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_VendaId",
                table: "Lancamentos",
                column: "VendaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Lancamentos");

            migrationBuilder.DropTable(
                name: "ContasFinanceiras");
        }
    }
}
