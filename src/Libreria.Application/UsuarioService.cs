using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class UsuarioService(
    IUsuarioRepository usuarios,
    IPasswordService passwords,
    AuthService auth,
    IUnitOfWork uow,
    IValidator<CrearUsuarioRequest> validadorCrear,
    IValidator<CambiarPasswordRequest> validadorCambio,
    IValidator<RestablecerPasswordRequest> validadorRestablecer)
{
    public async Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct) =>
        (await usuarios.ListarAsync(ct)).Select(UsuarioResponse.De).ToList();

    public async Task<UsuarioResponse> CrearAsync(CrearUsuarioRequest r, CancellationToken ct)
    {
        await validadorCrear.ValidateAndThrowAsync(r, ct);
        var correo = r.Correo.Trim().ToLowerInvariant();
        if (await usuarios.ObtenerPorCorreoAsync(correo, ct) is not null)
            throw new ConflictoException($"Ya existe un usuario con el correo {correo}.");

        var usuario = new Usuario(correo, r.Nombre.Trim(), r.Rol);
        usuario.EstablecerPasswordHash(passwords.Hash(usuario, r.Password));
        usuarios.Agregar(usuario);
        await uow.GuardarCambiosAsync(ct);
        return UsuarioResponse.De(usuario);
    }

    public async Task CambiarEstadoAsync(int id, bool activo, int solicitanteId, CancellationToken ct)
    {
        // Así siempre queda al menos el administrador que hace el cambio.
        if (id == solicitanteId && !activo)
            throw new ReglaNegocioException("No puedes desactivar tu propia cuenta.");

        var usuario = await BuscarAsync(id, ct);
        if (activo)
        {
            usuario.Activar();
        }
        else
        {
            usuario.Desactivar();
            await auth.RevocarTodoAsync(id, ct);
        }

        await uow.GuardarCambiosAsync(ct);
    }

    public async Task CambiarPasswordAsync(int id, CambiarPasswordRequest r, CancellationToken ct)
    {
        await validadorCambio.ValidateAndThrowAsync(r, ct);
        var usuario = await BuscarAsync(id, ct);
        if (!passwords.Verificar(usuario, r.PasswordActual))
            throw new ReglaNegocioException("La contraseña actual no es correcta.");

        await GuardarPasswordAsync(usuario, r.PasswordNueva, ct);
    }

    public async Task RestablecerPasswordAsync(int id, RestablecerPasswordRequest r, CancellationToken ct)
    {
        await validadorRestablecer.ValidateAndThrowAsync(r, ct);
        await GuardarPasswordAsync(await BuscarAsync(id, ct), r.PasswordNueva, ct);
    }

    private async Task GuardarPasswordAsync(Usuario usuario, string password, CancellationToken ct)
    {
        usuario.EstablecerPasswordHash(passwords.Hash(usuario, password));
        await auth.RevocarTodoAsync(usuario.Id, ct);
        await uow.GuardarCambiosAsync(ct);
    }

    private async Task<Usuario> BuscarAsync(int id, CancellationToken ct) =>
        await usuarios.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el usuario {id}.");
}
