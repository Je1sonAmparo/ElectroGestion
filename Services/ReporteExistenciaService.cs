using System.Globalization;
using ElectroGestion.Context;
using ElectroGestion.Models;
using Microsoft.EntityFrameworkCore;

namespace ElectroGestion.Services;

public sealed record FilaExistencia(string Codigo, string Articulo, string Categoria, int Existencia, decimal Precio, int Entradas, int Salidas)
{
    public decimal Valor => Existencia * Precio;
    // Mismos estados que la pantalla de Inventario.
    public string Estado => Existencia > 0 ? "Con stock" : "Sin stock";
}

public sealed record MesMovimientos(DateTime Mes, string Etiqueta, int Entradas, int Salidas);

public sealed record DatosReporteExistencia(IReadOnlyList<FilaExistencia> Articulos, IReadOnlyList<MesMovimientos> Meses);

public class ReporteExistenciaService(IDbContextFactory<Contexto> contextFactory)
{
    // Límite para que la gráfica mensual siga siendo legible.
    public const int MesesMaximos = 24;

    public async Task<List<string>> CategoriasAsync()
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.ArticulosInventario.AsNoTracking().Where(a => a.Categoria != "")
            .Select(a => a.Categoria).Distinct().OrderBy(c => c).ToListAsync();
    }

    public async Task<DatosReporteExistencia> ObtenerAsync(DateTime desde, DateTime hasta, string? categoria)
    {
        if (hasta < desde) (desde, hasta) = (hasta, desde);
        var inicio = desde.Date;
        var finExclusivo = hasta.Date.AddDays(1);

        await using var db = await contextFactory.CreateDbContextAsync();
        var consultaArticulos = db.ArticulosInventario.AsNoTracking();
        if (!string.IsNullOrEmpty(categoria)) consultaArticulos = consultaArticulos.Where(a => a.Categoria == categoria);
        var articulos = await consultaArticulos.ToListAsync();
        var ids = articulos.Select(a => a.Id).ToList();

        var movimientos = await db.MovimientosInventario.AsNoTracking()
            .Where(m => m.Fecha >= inicio && m.Fecha < finExclusivo && ids.Contains(m.ArticuloInventarioId))
            .Select(m => new { m.ArticuloInventarioId, m.Fecha, m.Tipo, m.Cantidad })
            .ToListAsync();

        var porArticulo = movimientos.GroupBy(m => m.ArticuloInventarioId).ToDictionary(g => g.Key, g => (
            Entradas: g.Where(m => m.Tipo == MovimientoInventario.Entrada).Sum(m => m.Cantidad),
            Salidas: g.Where(m => m.Tipo == MovimientoInventario.Salida).Sum(m => m.Cantidad)));

        var filas = articulos.Select(a =>
        {
            porArticulo.TryGetValue(a.Id, out var mov);
            return new FilaExistencia(a.Codigo, a.Nombre, string.IsNullOrWhiteSpace(a.Categoria) ? "Sin categoría" : a.Categoria,
                a.Cantidad, a.PrecioUnidad, mov.Entradas, mov.Salidas);
        }).OrderByDescending(f => f.Valor).ThenBy(f => f.Articulo).ToList();

        var cultura = CultureInfo.GetCultureInfo("es-DO");
        var primerMes = new DateTime(inicio.Year, inicio.Month, 1);
        var ultimoMes = new DateTime(hasta.Year, hasta.Month, 1);
        var cantidadMeses = Math.Min(MesesMaximos, (ultimoMes.Year - primerMes.Year) * 12 + ultimoMes.Month - primerMes.Month + 1);
        primerMes = ultimoMes.AddMonths(1 - cantidadMeses);
        var meses = Enumerable.Range(0, cantidadMeses).Select(i =>
        {
            var mes = primerMes.AddMonths(i);
            var delMes = movimientos.Where(m => m.Fecha.Year == mes.Year && m.Fecha.Month == mes.Month).ToList();
            return new MesMovimientos(mes, mes.ToString("MMM", cultura).TrimEnd('.'),
                delMes.Where(m => m.Tipo == MovimientoInventario.Entrada).Sum(m => m.Cantidad),
                delMes.Where(m => m.Tipo == MovimientoInventario.Salida).Sum(m => m.Cantidad));
        }).ToList();

        return new DatosReporteExistencia(filas, meses);
    }
}
