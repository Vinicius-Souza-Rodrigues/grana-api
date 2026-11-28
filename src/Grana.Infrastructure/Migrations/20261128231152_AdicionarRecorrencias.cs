using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grana.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarRecorrencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "id_recorrencia",
                table: "lancamentos",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "recorrencias",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    id_usuario = table.Column<Guid>(type: "uuid", nullable: false),
                    id_conta = table.Column<Guid>(type: "uuid", nullable: false),
                    id_categoria = table.Column<Guid>(type: "uuid", nullable: false),
                    valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    dia_do_mes = table.Column<int>(type: "integer", nullable: false),
                    data_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    descricao = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ativa = table.Column<bool>(type: "boolean", nullable: false),
                    ultima_data_gerada = table.Column<DateOnly>(type: "date", nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recorrencias", x => x.id);
                    table.ForeignKey(
                        name: "fk_recorrencias_categorias_id_categoria",
                        column: x => x.id_categoria,
                        principalTable: "categorias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recorrencias_contas_id_conta",
                        column: x => x.id_conta,
                        principalTable: "contas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recorrencias_usuarios_id_usuario",
                        column: x => x.id_usuario,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_lancamentos_id_recorrencia_data",
                table: "lancamentos",
                columns: new[] { "id_recorrencia", "data" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_recorrencias_id_categoria",
                table: "recorrencias",
                column: "id_categoria");

            migrationBuilder.CreateIndex(
                name: "ix_recorrencias_id_conta",
                table: "recorrencias",
                column: "id_conta");

            migrationBuilder.CreateIndex(
                name: "ix_recorrencias_id_usuario_ativa",
                table: "recorrencias",
                columns: new[] { "id_usuario", "ativa" });

            migrationBuilder.AddForeignKey(
                name: "fk_lancamentos_recorrencias_id_recorrencia",
                table: "lancamentos",
                column: "id_recorrencia",
                principalTable: "recorrencias",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_lancamentos_recorrencias_id_recorrencia",
                table: "lancamentos");

            migrationBuilder.DropTable(
                name: "recorrencias");

            migrationBuilder.DropIndex(
                name: "ix_lancamentos_id_recorrencia_data",
                table: "lancamentos");

            migrationBuilder.DropColumn(
                name: "id_recorrencia",
                table: "lancamentos");
        }
    }
}
