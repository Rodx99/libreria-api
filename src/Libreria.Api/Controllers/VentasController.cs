using Libreria.Application;
using Microsoft.AspNetCore.Mvc;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api/ventas")]
public sealed class VentasController(VentaService ventas) : ControllerBase
{
    /// <summary>Registra una venta y descuenta el stock en una sola transacción.</summary>
    [HttpPost]
    [ProducesResponseType<VentaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Registrar(RegistrarVentaRequest request, CancellationToken ct)
    {
        var usuarioId = int.Parse(User.FindFirst("sub")!.Value);
        var venta = await ventas.RegistrarAsync(request, usuarioId, ct);
        return CreatedAtAction(nameof(Obtener), new { id = venta.Id }, venta);
    }

    [HttpGet("{id:int}")]
    public async Task<VentaResponse> Obtener(int id, CancellationToken ct) => await ventas.ObtenerAsync(id, ct);
}
