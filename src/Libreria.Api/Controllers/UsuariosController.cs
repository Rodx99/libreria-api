using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
public sealed class UsuariosController(UsuarioService usuarios) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IReadOnlyList<UsuarioResponse>> Listar(CancellationToken ct) => await usuarios.ListarAsync(ct);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(CrearUsuarioRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await usuarios.CrearAsync(request, ct));

    /// <summary>Activa o desactiva una cuenta. Desactivar cierra sus sesiones.</summary>
    [HttpPut("{id:int}/estado")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoRequest request, CancellationToken ct)
    {
        await usuarios.CambiarEstadoAsync(id, request.Activo, User.Id(), ct);
        return NoContent();
    }

    /// <summary>El administrador asigna una contraseña nueva a otra cuenta.</summary>
    [HttpPut("{id:int}/password")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Restablecer(int id, RestablecerPasswordRequest request, CancellationToken ct)
    {
        await usuarios.RestablecerPasswordAsync(id, request, ct);
        return NoContent();
    }

    /// <summary>Cambia la contraseña propia. Hay que volver a iniciar sesión.</summary>
    [HttpPut("me/password")]
    [EnableRateLimiting(Politicas.Login)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordRequest request, CancellationToken ct)
    {
        await usuarios.CambiarPasswordAsync(User.Id(), request, ct);
        return NoContent();
    }
}
