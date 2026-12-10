using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class CatalogoController(CatalogoService catalogo) : ControllerBase
{
    [HttpGet("autores")]
    public async Task<IReadOnlyList<Autor>> Autores(CancellationToken ct) => await catalogo.AutoresAsync(ct);

    [HttpPost("autores")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<Autor>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearAutor(CrearAutorRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalogo.CrearAutorAsync(request, ct));

    [HttpGet("categorias")]
    public async Task<IReadOnlyList<Categoria>> Categorias(CancellationToken ct) => await catalogo.CategoriasAsync(ct);

    [HttpPost("categorias")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<Categoria>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearCategoria(CrearCategoriaRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalogo.CrearCategoriaAsync(request, ct));

    [HttpGet("clientes")]
    public async Task<IReadOnlyList<Cliente>> Clientes(CancellationToken ct) => await catalogo.ClientesAsync(ct);

    [HttpPost("clientes")]
    [ProducesResponseType<Cliente>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearCliente(CrearClienteRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalogo.CrearClienteAsync(request, ct));
}
