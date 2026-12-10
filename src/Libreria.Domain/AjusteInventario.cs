namespace Libreria.Domain;

public enum MotivoAjuste
{
    Danado,
    Perdida,
    ConteoFisico,
    Otro
}

/// <summary>
/// Corrección manual del stock fuera de ventas y compras, con motivo y responsable.
/// Guarda el stock de antes y de después para poder auditarlo.
/// </summary>
public sealed class AjusteInventario
{
    private AjusteInventario() { }

    public int Id { get; private set; }
    public DateTime Fecha { get; private set; }
    public int LibroId { get; private set; }
    public Libro? Libro { get; private set; }
    public int UsuarioId { get; private set; }
    public MotivoAjuste Motivo { get; private set; }
    /// <summary>Positivo suma, negativo resta.</summary>
    public int Cantidad { get; private set; }
    public int StockAnterior { get; private set; }
    public int StockNuevo { get; private set; }
    public string? Observacion { get; private set; }

    public static AjusteInventario Registrar(Libro libro, int cantidad, MotivoAjuste motivo, string? observacion,
        int usuarioId, DateTime fechaUtc)
    {
        if (!libro.Activo) throw new ReglaNegocioException($"'{libro.Titulo}' está dado de baja.");
        if (cantidad == 0) throw new ReglaNegocioException("El ajuste no puede ser de cero unidades.");
        if (motivo is MotivoAjuste.Danado or MotivoAjuste.Perdida && cantidad > 0)
            throw new ReglaNegocioException("Un daño o una pérdida solo puede restar stock.");
        if (motivo == MotivoAjuste.Otro && string.IsNullOrWhiteSpace(observacion))
            throw new ReglaNegocioException("Con el motivo 'Otro' hay que explicar el ajuste.");

        var anterior = libro.Stock;
        if (cantidad > 0) libro.ReponerStock(cantidad);
        else libro.DescontarStock(-cantidad);

        return new AjusteInventario
        {
            Fecha = fechaUtc,
            LibroId = libro.Id,
            Libro = libro,
            UsuarioId = usuarioId,
            Motivo = motivo,
            Cantidad = cantidad,
            StockAnterior = anterior,
            StockNuevo = libro.Stock,
            Observacion = string.IsNullOrWhiteSpace(observacion) ? null : observacion.Trim()
        };
    }
}
