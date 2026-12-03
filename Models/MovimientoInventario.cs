using System.ComponentModel.DataAnnotations;

namespace ElectroGestion.Models;

// Historial de entradas y salidas de unidades del almacén.
public class MovimientoInventario
{
    public const string Entrada = "Entrada";
    public const string Salida = "Salida";

    public int Id { get; set; }
    public int ArticuloInventarioId { get; set; }
    public DateTime Fecha { get; set; }
    [MaxLength(10)] public string Tipo { get; set; } = Entrada;
    public int Cantidad { get; set; }
    [MaxLength(60)] public string Motivo { get; set; } = "";
    public int? VentaId { get; set; }
}
