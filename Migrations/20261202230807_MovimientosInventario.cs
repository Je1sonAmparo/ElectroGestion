using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElectroGestion.Migrations
{
    /// <inheritdoc />
    public partial class MovimientosInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MovimientosInventario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ArticuloInventarioId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    VentaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosInventario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_ArticulosInventario_ArticuloInventarioId",
                        column: x => x.ArticuloInventarioId,
                        principalTable: "ArticulosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ArticuloInventarioId",
                table: "MovimientosInventario",
                column: "ArticuloInventarioId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_Fecha_Tipo",
                table: "MovimientosInventario",
                columns: new[] { "Fecha", "Tipo" });

            // Las ventas registradas antes de este historial ya descontaron stock: se guardan como salidas.
            migrationBuilder.Sql(@"
INSERT INTO MovimientosInventario (ArticuloInventarioId, Fecha, Tipo, Cantidad, Motivo, VentaId)
SELECT d.ArticuloInventarioId, v.FechaVenta, N'Salida', d.Cantidad, N'Venta', v.Id
FROM DetallesVenta d
INNER JOIN Ventas v ON v.Id = d.VentaId
WHERE v.Estado = N'Registrada' AND v.IsDeleted = 0 AND v.FechaVenta IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MovimientosInventario");
        }
    }
}
