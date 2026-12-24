using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CriaLab.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DetalhesEBaixaDeEstoque : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "detalhes",
                table: "pedido_itens",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "estoque_baixado",
                table: "pedido_itens",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "detalhes",
                table: "pedido_itens");

            migrationBuilder.DropColumn(
                name: "estoque_baixado",
                table: "pedido_itens");
        }
    }
}
