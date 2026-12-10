using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConsultasPlaca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConsultasPlaca",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Placa = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    ConsultadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    UsuarioNome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Encontrado = table.Column<bool>(type: "boolean", nullable: false),
                    Preco = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Gratis = table.Column<bool>(type: "boolean", nullable: false),
                    IdFornecedor = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Dados = table.Column<string>(type: "jsonb", nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultasPlaca", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultasPlaca_LojaId",
                table: "ConsultasPlaca",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsultasPlaca_LojaId_ConsultadaEm",
                table: "ConsultasPlaca",
                columns: new[] { "LojaId", "ConsultadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultasPlaca_LojaId_Placa_ConsultadaEm",
                table: "ConsultasPlaca",
                columns: new[] { "LojaId", "Placa", "ConsultadaEm" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsultasPlaca");
        }
    }
}
