using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api/inventario/ajustes")]
[Authorize(Roles = Roles.Admin)]
public sealed class InventarioController(InventarioService inventario) : ControllerBase
{
    /// <summary>Corrige el stock por daño, pérdida o conteo físico. Cantidad positiva suma, negativa resta.</summary>
    [HttpPost]
    [ProducesResponseType<AjusteResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Registrar(RegistrarAjusteRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await inventario.RegistrarAsync(request, User.Id(), ct));

    /// <summary>Historial de ajustes, del más reciente al más antiguo.</summary>
    [HttpGet]
    public async Task<PaginaResult<AjusteResponse>> Buscar(int? libroId, int page = 1, int pageSize = 20,
        CancellationToken ct = default) => await inventario.BuscarAsync(new(libroId, page, pageSize), ct);
}
