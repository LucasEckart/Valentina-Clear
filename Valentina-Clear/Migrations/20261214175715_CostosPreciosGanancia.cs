using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Valentina_Clear.Migrations
{
    /// <inheritdoc />
    public partial class CostosPreciosGanancia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CostoUnitario",
                table: "VentaItems",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecioProducto",
                table: "VentaItems",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Costo",
                table: "Productos",
                type: "numeric(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CostoUnitario",
                table: "VentaItems");

            migrationBuilder.DropColumn(
                name: "PrecioProducto",
                table: "VentaItems");

            migrationBuilder.DropColumn(
                name: "Costo",
                table: "Productos");
        }
    }
}
