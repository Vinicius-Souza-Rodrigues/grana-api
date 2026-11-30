using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grana.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarChaveIdempotenciaTransferencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "chave_idempotencia",
                table: "transferencias",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_transferencias_id_usuario_chave_idempotencia",
                table: "transferencias",
                columns: new[] { "id_usuario", "chave_idempotencia" },
                unique: true,
                filter: "chave_idempotencia IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_transferencias_id_usuario_chave_idempotencia",
                table: "transferencias");

            migrationBuilder.DropColumn(
                name: "chave_idempotencia",
                table: "transferencias");
        }
    }
}
