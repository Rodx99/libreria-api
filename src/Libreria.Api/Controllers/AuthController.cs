using Libreria.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Libreria.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Inicia sesión y devuelve el JWT.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.Login)]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<TokenResponse> Login(LoginRequest request, CancellationToken ct) =>
        await auth.LoginAsync(request, ct);

    /// <summary>Cambia un refresh token por una sesión nueva. El anterior deja de servir.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.Login)]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<TokenResponse> Refrescar(RefreshRequest request, CancellationToken ct) =>
        await auth.RefrescarAsync(request, ct);

    /// <summary>Cierra la sesión revocando el refresh token.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting(Politicas.Login)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(request, ct);
        return NoContent();
    }
}
