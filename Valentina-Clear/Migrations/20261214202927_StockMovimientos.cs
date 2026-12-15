using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Valentina_Clear.Migrations
{
    /// <inheritdoc />
    public partial class StockMovimientos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "StockMinimo",
                table: "Productos",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MovimientosStock",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductoId = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Cantidad = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    VentaId = table.Column<int>(type: "integer", nullable: true),
                    Motivo = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsuarioId = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosStock", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosStock_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosStock_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosStock_Ventas_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Ventas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_ProductoId_Id",
                table: "MovimientosStock",
                columns: new[] { "ProductoId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_UsuarioId",
                table: "MovimientosStock",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_VentaId",
                table: "MovimientosStock",
                column: "VentaId");

            // F-06, límite duro: los movimientos no se borran ni se editan (un error se corrige con otro movimiento).
            // La base rechaza cualquier UPDATE, DELETE o TRUNCATE sobre la tabla, venga de donde venga.
            migrationBuilder.Sql("""
                CREATE FUNCTION movimientos_stock_solo_insercion() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'Los movimientos de stock no se pueden modificar ni borrar.';
                END
                $$;

                CREATE TRIGGER movimientos_stock_sin_cambios
                    BEFORE UPDATE OR DELETE ON "MovimientosStock"
                    FOR EACH ROW EXECUTE FUNCTION movimientos_stock_solo_insercion();

                CREATE TRIGGER movimientos_stock_sin_vaciar
                    BEFORE TRUNCATE ON "MovimientosStock"
                    FOR EACH STATEMENT EXECUTE FUNCTION movimientos_stock_solo_insercion();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS movimientos_stock_sin_vaciar ON "MovimientosStock";
                DROP TRIGGER IF EXISTS movimientos_stock_sin_cambios ON "MovimientosStock";
                DROP FUNCTION IF EXISTS movimientos_stock_solo_insercion();
                """);

            migrationBuilder.DropTable(
                name: "MovimientosStock");

            migrationBuilder.DropColumn(
                name: "StockMinimo",
                table: "Productos");
        }
    }
}
