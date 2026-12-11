using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdminCobranca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "CobrancaDesde",
                table: "Lojas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiaVencimento",
                table: "Lojas",
                type: "integer",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<decimal>(
                name: "Mensalidade",
                table: "Lojas",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ObservacaoCobranca",
                table: "Lojas",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecoConsultaPlaca",
                table: "Lojas",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "FaturasLojas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Competencia = table.Column<DateOnly>(type: "date", nullable: false),
                    Vencimento = table.Column<DateOnly>(type: "date", nullable: false),
                    Mensalidade = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    ConsultasPlaca = table.Column<int>(type: "integer", nullable: false),
                    PrecoConsultaPlaca = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    Desconto = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PagaEm = table.Column<DateOnly>(type: "date", nullable: true),
                    FormaPagamento = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Observacao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaturasLojas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FaturasLojas_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FaturasLojas_LojaId_Competencia",
                table: "FaturasLojas",
                columns: new[] { "LojaId", "Competencia" },
                unique: true,
                filter: "\"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_FaturasLojas_Status_Vencimento",
                table: "FaturasLojas",
                columns: new[] { "Status", "Vencimento" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FaturasLojas");

            migrationBuilder.DropColumn(
                name: "CobrancaDesde",
                table: "Lojas");

            migrationBuilder.DropColumn(
                name: "DiaVencimento",
                table: "Lojas");

            migrationBuilder.DropColumn(
                name: "Mensalidade",
                table: "Lojas");

            migrationBuilder.DropColumn(
                name: "ObservacaoCobranca",
                table: "Lojas");

            migrationBuilder.DropColumn(
                name: "PrecoConsultaPlaca",
                table: "Lojas");
        }
    }
}
