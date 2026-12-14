using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Valentina_Clear.Migrations
{
    /// <inheritdoc />
    public partial class CatalogoSimple : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VentaItems_ProductosSku_ProductoSkuId",
                table: "VentaItems");

            migrationBuilder.RenameColumn(
                name: "ProductoSkuId",
                table: "VentaItems",
                newName: "ProductoId");

            migrationBuilder.RenameIndex(
                name: "IX_VentaItems_VentaId_ProductoSkuId",
                table: "VentaItems",
                newName: "IX_VentaItems_VentaId_ProductoId");

            migrationBuilder.RenameIndex(
                name: "IX_VentaItems_ProductoSkuId",
                table: "VentaItems",
                newName: "IX_VentaItems_ProductoId");

            migrationBuilder.CreateTable(
                name: "Productos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    CategoriaId = table.Column<int>(type: "integer", nullable: false),
                    MarcaId = table.Column<int>(type: "integer", nullable: true),
                    TamanoCantidad = table.Column<decimal>(type: "numeric", nullable: true),
                    TamanoUnidad = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    CodigoBarra = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PrecioVenta = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Productos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Productos_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Productos_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Productos_CategoriaId",
                table: "Productos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Productos_MarcaId",
                table: "Productos",
                column: "MarcaId");

            migrationBuilder.CreateIndex(
                name: "IX_Productos_Nombre",
                table: "Productos",
                column: "Nombre");

            // F-10: cada presentación pasa a ser un producto, con el MISMO Id
            // (así los ítems de venta siguen apuntando al producto correcto).
            // Nombre = producto base + marca + tamaño, por ejemplo "Lavandina Ayudín 1 L".
            // Si dos presentaciones compartían código de barras, lo conserva la primera.
            migrationBuilder.Sql("""
                INSERT INTO "Productos" ("Id", "Nombre", "CategoriaId", "MarcaId", "TamanoCantidad", "TamanoUnidad", "CodigoBarra", "PrecioVenta", "Activo")
                OVERRIDING SYSTEM VALUE
                SELECT s."Id",
                       left(concat_ws(' ', pb."Nombre", m."Nombre",
                            CASE WHEN s."TamanoUnidad" = 'Unidad'
                                 THEN 'x ' || replace(trim_scale(s."TamanoCantidad")::text, '.', ',')
                                 ELSE replace(trim_scale(s."TamanoCantidad")::text, '.', ',') || ' ' || s."TamanoUnidad"
                            END), 160),
                       pb."CategoriaId",
                       s."MarcaId",
                       s."TamanoCantidad",
                       s."TamanoUnidad",
                       CASE WHEN row_number() OVER (PARTITION BY s."CodigoBarra" ORDER BY s."Id") = 1 THEN s."CodigoBarra" END,
                       s."PrecioVenta",
                       s."Activo"
                FROM "ProductosSku" s
                JOIN "ProductosBase" pb ON pb."Id" = s."ProductoBaseId"
                JOIN "Marcas" m ON m."Id" = s."MarcaId";

                SELECT setval(pg_get_serial_sequence('"Productos"', 'Id'),
                              COALESCE((SELECT MAX("Id") FROM "Productos"), 0) + 1, false);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Productos_CodigoBarra",
                table: "Productos",
                column: "CodigoBarra",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_VentaItems_Productos_ProductoId",
                table: "VentaItems",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropTable(
                name: "ProductosSku");

            migrationBuilder.DropTable(
                name: "ProductosBase");
        }

        /// <inheritdoc />
        /// <remarks>Vuelve al modelo anterior, pero sin datos de catálogo (falla si hay ventas). Ver D-21.</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VentaItems_Productos_ProductoId",
                table: "VentaItems");

            migrationBuilder.DropTable(
                name: "Productos");

            migrationBuilder.RenameColumn(
                name: "ProductoId",
                table: "VentaItems",
                newName: "ProductoSkuId");

            migrationBuilder.RenameIndex(
                name: "IX_VentaItems_VentaId_ProductoId",
                table: "VentaItems",
                newName: "IX_VentaItems_VentaId_ProductoSkuId");

            migrationBuilder.RenameIndex(
                name: "IX_VentaItems_ProductoId",
                table: "VentaItems",
                newName: "IX_VentaItems_ProductoSkuId");

            migrationBuilder.CreateTable(
                name: "ProductosBase",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CategoriaId = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductosBase", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductosBase_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductosSku",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MarcaId = table.Column<int>(type: "integer", nullable: false),
                    ProductoBaseId = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CodigoBarra = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PrecioVenta = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    TamanoCantidad = table.Column<decimal>(type: "numeric", nullable: false),
                    TamanoUnidad = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductosSku", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductosSku_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductosSku_ProductosBase_ProductoBaseId",
                        column: x => x.ProductoBaseId,
                        principalTable: "ProductosBase",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductosBase_CategoriaId",
                table: "ProductosBase",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductosBase_Nombre",
                table: "ProductosBase",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_ProductosSku_CodigoBarra",
                table: "ProductosSku",
                column: "CodigoBarra");

            migrationBuilder.CreateIndex(
                name: "IX_ProductosSku_MarcaId",
                table: "ProductosSku",
                column: "MarcaId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductosSku_ProductoBaseId",
                table: "ProductosSku",
                column: "ProductoBaseId");

            migrationBuilder.AddForeignKey(
                name: "FK_VentaItems_ProductosSku_ProductoSkuId",
                table: "VentaItems",
                column: "ProductoSkuId",
                principalTable: "ProductosSku",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
