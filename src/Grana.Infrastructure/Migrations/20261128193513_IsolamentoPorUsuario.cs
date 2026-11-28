using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grana.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IsolamentoPorUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM lancamentos;");
            migrationBuilder.Sql("DELETE FROM transferencias;");
            migrationBuilder.Sql("DELETE FROM contas;");
            migrationBuilder.Sql("DELETE FROM categorias;");

            migrationBuilder.DropIndex(
                name: "ix_lancamentos_data",
                table: "lancamentos");

            migrationBuilder.DropIndex(
                name: "ix_contas_nome",
                table: "contas");

            migrationBuilder.DropIndex(
                name: "ix_categorias_tipo_categoria_nome",
                table: "categorias");

            migrationBuilder.AddColumn<Guid>(
                name: "id_usuario",
                table: "transferencias",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "id_usuario",
                table: "lancamentos",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "id_usuario",
                table: "contas",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "id_usuario",
                table: "categorias",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "ix_transferencias_id_usuario",
                table: "transferencias",
                column: "id_usuario");

            migrationBuilder.CreateIndex(
                name: "ix_lancamentos_id_usuario_data",
                table: "lancamentos",
                columns: new[] { "id_usuario", "data" });

            migrationBuilder.CreateIndex(
                name: "ix_contas_id_usuario_nome",
                table: "contas",
                columns: new[] { "id_usuario", "nome" },
                unique: true,
                filter: "status_atividade_conta = 1");

            migrationBuilder.CreateIndex(
                name: "ix_categorias_id_usuario_tipo_categoria_nome",
                table: "categorias",
                columns: new[] { "id_usuario", "tipo_categoria", "nome" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_categorias_usuarios_id_usuario",
                table: "categorias",
                column: "id_usuario",
                principalTable: "usuarios",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contas_usuarios_id_usuario",
                table: "contas",
                column: "id_usuario",
                principalTable: "usuarios",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_lancamentos_usuarios_id_usuario",
                table: "lancamentos",
                column: "id_usuario",
                principalTable: "usuarios",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_transferencias_usuarios_id_usuario",
                table: "transferencias",
                column: "id_usuario",
                principalTable: "usuarios",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_categorias_usuarios_id_usuario",
                table: "categorias");

            migrationBuilder.DropForeignKey(
                name: "fk_contas_usuarios_id_usuario",
                table: "contas");

            migrationBuilder.DropForeignKey(
                name: "fk_lancamentos_usuarios_id_usuario",
                table: "lancamentos");

            migrationBuilder.DropForeignKey(
                name: "fk_transferencias_usuarios_id_usuario",
                table: "transferencias");

            migrationBuilder.DropIndex(
                name: "ix_transferencias_id_usuario",
                table: "transferencias");

            migrationBuilder.DropIndex(
                name: "ix_lancamentos_id_usuario_data",
                table: "lancamentos");

            migrationBuilder.DropIndex(
                name: "ix_contas_id_usuario_nome",
                table: "contas");

            migrationBuilder.DropIndex(
                name: "ix_categorias_id_usuario_tipo_categoria_nome",
                table: "categorias");

            migrationBuilder.DropColumn(
                name: "id_usuario",
                table: "transferencias");

            migrationBuilder.DropColumn(
                name: "id_usuario",
                table: "lancamentos");

            migrationBuilder.DropColumn(
                name: "id_usuario",
                table: "contas");

            migrationBuilder.DropColumn(
                name: "id_usuario",
                table: "categorias");

            migrationBuilder.CreateIndex(
                name: "ix_lancamentos_data",
                table: "lancamentos",
                column: "data");

            migrationBuilder.CreateIndex(
                name: "ix_contas_nome",
                table: "contas",
                column: "nome",
                unique: true,
                filter: "status_atividade_conta = 1");

            migrationBuilder.CreateIndex(
                name: "ix_categorias_tipo_categoria_nome",
                table: "categorias",
                columns: new[] { "tipo_categoria", "nome" },
                unique: true);
        }
    }
}
