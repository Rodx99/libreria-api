using System.ComponentModel.DataAnnotations;
using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize(Roles = Roles.Admin)]
public sealed class ReportesController(ReporteService reportes) : ControllerBase
{
    /// <summary>Total vendido entre dos fechas (inclusive, hora de Bolivia).</summary>
    [HttpGet("ventas")]
    public async Task<ReporteVentas> Ventas([Required] DateOnly? desde, [Required] DateOnly? hasta,
        CancellationToken ct) => await reportes.VentasAsync(desde!.Value, hasta!.Value, ct);

    [HttpGet("top-libros")]
    public async Task<IReadOnlyList<LibroMasVendido>> TopLibros(int n = 10, CancellationToken ct = default) =>
        await reportes.TopLibrosAsync(n, ct);

    [HttpGet("clientes-frecuentes")]
    public async Task<IReadOnlyList<ClienteFrecuente>> ClientesFrecuentes(int n = 10, CancellationToken ct = default) =>
        await reportes.ClientesFrecuentesAsync(n, ct);
}
