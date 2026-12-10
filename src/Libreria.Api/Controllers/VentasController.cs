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
        var venta = await ventas.RegistrarAsync(request, User.Id(), ct);
        return CreatedAtAction(nameof(Obtener), new { id = venta.Id }, venta);
    }

    [HttpGet("{id:int}")]
    public async Task<VentaResponse> Obtener(int id, CancellationToken ct) => await ventas.ObtenerAsync(id, ct);
}
