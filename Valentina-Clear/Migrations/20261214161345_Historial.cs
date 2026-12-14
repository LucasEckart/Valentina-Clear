using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Valentina_Clear.Migrations
{
    /// <inheritdoc />
    public partial class Historial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Historial",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsuarioId = table.Column<string>(type: "text", nullable: true),
                    UsuarioNombre = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Accion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    EntidadId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    EntidadNombre = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Cambios = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Historial", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Historial_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Historial_FechaHora",
                table: "Historial",
                column: "FechaHora");

            migrationBuilder.CreateIndex(
                name: "IX_Historial_Tipo_FechaHora",
                table: "Historial",
                columns: new[] { "Tipo", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_Historial_UsuarioId",
                table: "Historial",
                column: "UsuarioId");

            // F-03, límite duro: nadie puede modificar ni borrar el historial desde el sistema.
            // La base rechaza cualquier UPDATE, DELETE o TRUNCATE sobre la tabla, venga de donde venga.
            migrationBuilder.Sql("""
                CREATE FUNCTION historial_solo_insercion() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'El historial no se puede modificar ni borrar.';
                END
                $$;

                CREATE TRIGGER historial_sin_cambios
                    BEFORE UPDATE OR DELETE ON "Historial"
                    FOR EACH ROW EXECUTE FUNCTION historial_solo_insercion();

                CREATE TRIGGER historial_sin_vaciar
                    BEFORE TRUNCATE ON "Historial"
                    FOR EACH STATEMENT EXECUTE FUNCTION historial_solo_insercion();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS historial_sin_vaciar ON "Historial";
                DROP TRIGGER IF EXISTS historial_sin_cambios ON "Historial";
                DROP FUNCTION IF EXISTS historial_solo_insercion();
                """);

            migrationBuilder.DropTable(
                name: "Historial");
        }
    }
}
