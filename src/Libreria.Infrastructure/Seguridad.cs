using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Identity;

namespace Libreria.Infrastructure;

internal sealed class PasswordService(IPasswordHasher<Usuario> hasher) : IPasswordService
{
    public string Hash(Usuario usuario, string password) => hasher.HashPassword(usuario, password);

    public bool Verificar(Usuario usuario, string password) =>
        hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password) != PasswordVerificationResult.Failed;
}
