using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api/libros")]
public sealed class LibrosController(LibroService libros) : ControllerBase
{
    /// <summary>Lista paginada. Filtra por categoría y busca por título, autor o ISBN.</summary>
    [HttpGet]
    public async Task<PaginaResult<LibroResponse>> Buscar(string? categoria, string? q, int page = 1,
        int pageSize = 20, CancellationToken ct = default) =>
        await libros.BuscarAsync(new(categoria, q, page, pageSize), ct);

    [HttpGet("{id:int}")]
    public async Task<LibroResponse> Obtener(int id, CancellationToken ct) => await libros.ObtenerAsync(id, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<LibroResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(CrearLibroRequest request, CancellationToken ct)
    {
        var libro = await libros.CrearAsync(request, ct);
        return CreatedAtAction(nameof(Obtener), new { id = libro.Id }, libro);
    }

    /// <summary>Edita los datos del libro. El stock no se toca: cambia solo con ventas y compras.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<LibroResponse> Actualizar(int id, ActualizarLibroRequest request, CancellationToken ct) =>
        await libros.ActualizarAsync(id, request, ct);

    /// <summary>Baja lógica.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DarDeBaja(int id, CancellationToken ct)
    {
        await libros.DarDeBajaAsync(id, ct);
        return NoContent();
    }

    /// <summary>Libros en o por debajo del stock mínimo.</summary>
    [HttpGet("/api/inventario/alertas")]
    public async Task<IReadOnlyList<LibroResponse>> Alertas(CancellationToken ct) => await libros.AlertasAsync(ct);
}
