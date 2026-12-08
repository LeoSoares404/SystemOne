using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Contratos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ModelosContrato",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Titulo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Abertura = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Clausulas = table.Column<List<string>>(type: "text[]", nullable: false),
                    Fechamento = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Testemunhas = table.Column<bool>(type: "boolean", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModelosContrato", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ModelosContrato_LojaId",
                table: "ModelosContrato",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_ModelosContrato_LojaId_Tipo",
                table: "ModelosContrato",
                columns: new[] { "LojaId", "Tipo" },
                unique: true,
                filter: "\"Excluido\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ModelosContrato");
        }
    }
}
