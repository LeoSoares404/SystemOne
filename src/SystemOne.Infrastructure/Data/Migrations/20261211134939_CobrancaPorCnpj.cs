using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CobrancaPorCnpj : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FaturasLojas_LojaId_Competencia",
                table: "FaturasLojas");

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

            migrationBuilder.AddColumn<int>(
                name: "ComandosVoz",
                table: "FaturasLojas",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "EmpresaId",
                table: "FaturasLojas",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "PrecoComandoVoz",
                table: "FaturasLojas",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "CobrancaDesde",
                table: "Empresas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiaVencimento",
                table: "Empresas",
                type: "integer",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<decimal>(
                name: "Mensalidade",
                table: "Empresas",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ObservacaoCobranca",
                table: "Empresas",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecoComandoVoz",
                table: "Empresas",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecoConsultaPlaca",
                table: "Empresas",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "EmpresaId",
                table: "ConsultasPlaca",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FaturasLojas_EmpresaId_Competencia",
                table: "FaturasLojas",
                columns: new[] { "EmpresaId", "Competencia" },
                unique: true,
                filter: "\"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_FaturasLojas_LojaId_Competencia",
                table: "FaturasLojas",
                columns: new[] { "LojaId", "Competencia" });

            migrationBuilder.AddForeignKey(
                name: "FK_FaturasLojas_Empresas_EmpresaId",
                table: "FaturasLojas",
                column: "EmpresaId",
                principalTable: "Empresas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FaturasLojas_Empresas_EmpresaId",
                table: "FaturasLojas");

            migrationBuilder.DropIndex(
                name: "IX_FaturasLojas_EmpresaId_Competencia",
                table: "FaturasLojas");

            migrationBuilder.DropIndex(
                name: "IX_FaturasLojas_LojaId_Competencia",
                table: "FaturasLojas");

            migrationBuilder.DropColumn(
                name: "ComandosVoz",
                table: "FaturasLojas");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "FaturasLojas");

            migrationBuilder.DropColumn(
                name: "PrecoComandoVoz",
                table: "FaturasLojas");

            migrationBuilder.DropColumn(
                name: "CobrancaDesde",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "DiaVencimento",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "Mensalidade",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "ObservacaoCobranca",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "PrecoComandoVoz",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "PrecoConsultaPlaca",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "ConsultasPlaca");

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

            migrationBuilder.CreateIndex(
                name: "IX_FaturasLojas_LojaId_Competencia",
                table: "FaturasLojas",
                columns: new[] { "LojaId", "Competencia" },
                unique: true,
                filter: "\"Excluido\" = false");
        }
    }
}
