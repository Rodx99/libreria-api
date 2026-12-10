using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = Roles.Admin)]
public sealed class ComprasController(CompraService compras) : ControllerBase
{
    [HttpGet("proveedores")]
    public async Task<IReadOnlyList<ProveedorResponse>> Proveedores(CancellationToken ct) => await compras.ProveedoresAsync(ct);

    [HttpPost("proveedores")]
    [ProducesResponseType<ProveedorResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearProveedor(CrearProveedorRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await compras.CrearProveedorAsync(request, ct));

    /// <summary>Registra una compra y repone el stock en una sola transacción.</summary>
    [HttpPost("compras")]
    [ProducesResponseType<CompraResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Registrar(RegistrarCompraRequest request, CancellationToken ct)
    {
        var compra = await compras.RegistrarAsync(request, User.Id(), ct);
        return CreatedAtAction(nameof(Obtener), new { id = compra.Id }, compra);
    }

    [HttpGet("compras")]
    public async Task<PaginaResult<CompraResponse>> Buscar(int? proveedorId, int page = 1, int pageSize = 20,
        CancellationToken ct = default) => await compras.BuscarAsync(new(proveedorId, page, pageSize), ct);

    [HttpGet("compras/{id:int}")]
    public async Task<CompraResponse> Obtener(int id, CancellationToken ct) => await compras.ObtenerAsync(id, ct);
}
