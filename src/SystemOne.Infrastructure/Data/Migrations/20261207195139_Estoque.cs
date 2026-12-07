using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Estoque : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Veiculos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Operacao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Marca = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Modelo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    AnoFabricacao = table.Column<int>(type: "integer", nullable: false),
                    AnoModelo = table.Column<int>(type: "integer", nullable: false),
                    Combustivel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Cambio = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Carroceria = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Cor = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Portas = table.Column<int>(type: "integer", nullable: true),
                    Km = table.Column<int>(type: "integer", nullable: true),
                    Potencia = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Cilindradas = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    NumeroMotor = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Placa = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    Chassi = table.Column<string>(type: "character varying(17)", maxLength: 17, nullable: true),
                    Renavam = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    NumeroCrv = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CodigoSegurancaCrv = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    FipeCodigo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    ValorFipe = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    FipeReferencia = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PrecoCompra = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    PrecoVenda = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    PrecoVendaComTroca = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    ComissaoLojaPercentual = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    DataEntrada = table.Column<DateOnly>(type: "date", nullable: false),
                    DataNegociacao = table.Column<DateOnly>(type: "date", nullable: true),
                    DataVenda = table.Column<DateOnly>(type: "date", nullable: true),
                    IpvaAno = table.Column<int>(type: "integer", nullable: true),
                    IpvaValor = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    LicenciamentoValor = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    IpvaPago = table.Column<bool>(type: "boolean", nullable: false),
                    ProprietarioAnteriorNome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    DocumentoEmOutroNome = table.Column<bool>(type: "boolean", nullable: false),
                    DocumentoTransferidoParaLoja = table.Column<bool>(type: "boolean", nullable: false),
                    Opcionais = table.Column<List<string>>(type: "text[]", nullable: false),
                    UnicoDono = table.Column<bool>(type: "boolean", nullable: false),
                    Blindado = table.Column<bool>(type: "boolean", nullable: false),
                    Alienado = table.Column<bool>(type: "boolean", nullable: false),
                    GarantiaFabrica = table.Column<bool>(type: "boolean", nullable: false),
                    RevisoesEmConcessionaria = table.Column<bool>(type: "boolean", nullable: false),
                    Adaptado = table.Column<bool>(type: "boolean", nullable: false),
                    Localizacao = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ObservacaoAnuncio = table.Column<string>(type: "text", nullable: true),
                    ObservacaoInterna = table.Column<string>(type: "text", nullable: true),
                    ObservacaoDocumentacao = table.Column<string>(type: "text", nullable: true),
                    ObservacaoCompra = table.Column<string>(type: "text", nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veiculos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Veiculos_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeiculoDespesas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VeiculoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Categoria = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Pagador = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeiculoDespesas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VeiculoDespesas_Veiculos_VeiculoId",
                        column: x => x.VeiculoId,
                        principalTable: "Veiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeiculoHistoricos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VeiculoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    UsuarioNome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeiculoHistoricos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VeiculoHistoricos_Veiculos_VeiculoId",
                        column: x => x.VeiculoId,
                        principalTable: "Veiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeiculoDespesas_LojaId",
                table: "VeiculoDespesas",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_VeiculoDespesas_VeiculoId",
                table: "VeiculoDespesas",
                column: "VeiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_VeiculoHistoricos_LojaId",
                table: "VeiculoHistoricos",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_VeiculoHistoricos_VeiculoId_Data",
                table: "VeiculoHistoricos",
                columns: new[] { "VeiculoId", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Veiculos_LojaId",
                table: "Veiculos",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Veiculos_LojaId_Placa",
                table: "Veiculos",
                columns: new[] { "LojaId", "Placa" },
                unique: true,
                filter: "\"Placa\" IS NOT NULL AND \"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Veiculos_LojaId_Status",
                table: "Veiculos",
                columns: new[] { "LojaId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeiculoDespesas");

            migrationBuilder.DropTable(
                name: "VeiculoHistoricos");

            migrationBuilder.DropTable(
                name: "Veiculos");
        }
    }
}
