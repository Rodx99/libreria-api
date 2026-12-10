namespace Libreria.Domain;

/// <summary>Se violó una regla del negocio (stock insuficiente, venta vacía, etc.).</summary>
public sealed class ReglaNegocioException(string mensaje) : Exception(mensaje);
