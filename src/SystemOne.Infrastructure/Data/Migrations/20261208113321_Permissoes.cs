using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemOne.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Permissoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Lojas_LojaId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_LojaId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "ExcluidoEm",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "FuncionarioId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "LojaId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "Perfil",
                table: "Usuarios");

            migrationBuilder.RenameColumn(
                name: "Excluido",
                table: "Usuarios",
                newName: "AdministradorPlataforma");

            migrationBuilder.CreateTable(
                name: "Perfis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Permissoes = table.Column<List<string>>(type: "text[]", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Perfis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Perfis_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioLojas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Dono = table.Column<bool>(type: "boolean", nullable: false),
                    PerfilId = table.Column<Guid>(type: "uuid", nullable: true),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false),
                    FuncionarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LojaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Excluido = table.Column<bool>(type: "boolean", nullable: false),
                    ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioLojas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsuarioLojas_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioLojas_Perfis_PerfilId",
                        column: x => x.PerfilId,
                        principalTable: "Perfis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioLojas_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Perfis_LojaId",
                table: "Perfis",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Perfis_LojaId_Nome",
                table: "Perfis",
                columns: new[] { "LojaId", "Nome" },
                unique: true,
                filter: "\"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLojas_LojaId",
                table: "UsuarioLojas",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLojas_LojaId_UsuarioId",
                table: "UsuarioLojas",
                columns: new[] { "LojaId", "UsuarioId" },
                unique: true,
                filter: "\"Excluido\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLojas_PerfilId",
                table: "UsuarioLojas",
                column: "PerfilId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLojas_UsuarioId",
                table: "UsuarioLojas",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsuarioLojas");

            migrationBuilder.DropTable(
                name: "Perfis");

            migrationBuilder.RenameColumn(
                name: "AdministradorPlataforma",
                table: "Usuarios",
                newName: "Excluido");

            migrationBuilder.AddColumn<DateTime>(
                name: "ExcluidoEm",
                table: "Usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FuncionarioId",
                table: "Usuarios",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LojaId",
                table: "Usuarios",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "Perfil",
                table: "Usuarios",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_LojaId",
                table: "Usuarios",
                column: "LojaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Lojas_LojaId",
                table: "Usuarios",
                column: "LojaId",
                principalTable: "Lojas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
