namespace Libreria.Application;

public sealed class NoEncontradoException(string mensaje) : Exception(mensaje);
public sealed class ConflictoException(string mensaje) : Exception(mensaje);
public sealed class CredencialesInvalidasException() : Exception("Correo o contraseña incorrectos.");
public sealed class SesionInvalidaException() : Exception("La sesión no es válida. Inicia sesión de nuevo.");
