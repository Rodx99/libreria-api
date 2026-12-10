using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class InventarioService(
    IAjusteInventarioRepository ajustes,
    ILibroRepository libros,
    IUnitOfWork uow,
    IValidator<RegistrarAjusteRequest> validadorAjuste,
    IValidator<FiltroAjustes> validadorFiltro,
    TimeProvider reloj)
{
    /// <summary>Aplica el ajuste al stock y lo deja en el historial en una sola transacción.</summary>
    public async Task<AjusteResponse> RegistrarAsync(RegistrarAjusteRequest r, int usuarioId, CancellationToken ct)
    {
        await validadorAjuste.ValidateAndThrowAsync(r, ct);
        var libro = await libros.ObtenerAsync(r.LibroId, ct)
            ?? throw new NoEncontradoException($"No existe el libro {r.LibroId}.");

        var ajuste = AjusteInventario.Registrar(libro, r.Cantidad, r.Motivo, r.Observacion, usuarioId,
            reloj.GetUtcNow().UtcDateTime);
        ajustes.Agregar(ajuste);
        await uow.GuardarCambiosAsync(ct);
        return AjusteResponse.De(ajuste);
    }

    public async Task<PaginaResult<AjusteResponse>> BuscarAsync(FiltroAjustes filtro, CancellationToken ct)
    {
        await validadorFiltro.ValidateAndThrowAsync(filtro, ct);
        var pagina = await ajustes.BuscarAsync(filtro, ct);
        return new(pagina.Items.Select(AjusteResponse.De).ToList(), pagina.Total, pagina.Page, pagina.PageSize);
    }
}
