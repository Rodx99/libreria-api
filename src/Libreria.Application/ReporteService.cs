using FluentValidation;
using FluentValidation.Results;

namespace Libreria.Application;

public sealed class ReporteService(IReporteRepository reportes)
{
    /// <summary>Bolivia no tiene horario de verano: UTC-4 todo el año.</summary>
    public static readonly TimeSpan DesfaseBolivia = TimeSpan.FromHours(-4);
    private const int MaxTop = 100;

    public async Task<ReporteVentas> VentasAsync(DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        if (desde > hasta) throw Invalido("desde", "'desde' no puede ser posterior a 'hasta'.");
        if (hasta >= DateOnly.MaxValue.AddDays(-1)) throw Invalido("hasta", "Fecha fuera de rango.");

        var r = await reportes.VentasAsync(InicioDelDiaUtc(desde), InicioDelDiaUtc(hasta.AddDays(1)), ct);
        return new(desde, hasta, r.CantidadVentas, r.UnidadesVendidas, r.Total);
    }

    public Task<IReadOnlyList<LibroMasVendido>> TopLibrosAsync(int n, CancellationToken ct) =>
        reportes.TopLibrosAsync(ValidarTop(n), ct);

    public Task<IReadOnlyList<ClienteFrecuente>> ClientesFrecuentesAsync(int n, CancellationToken ct) =>
        reportes.ClientesFrecuentesAsync(ValidarTop(n), ct);

    public static DateTime InicioDelDiaUtc(DateOnly dia) =>
        new DateTimeOffset(dia.ToDateTime(TimeOnly.MinValue), DesfaseBolivia).UtcDateTime;

    private static int ValidarTop(int n) =>
        n is >= 1 and <= MaxTop ? n : throw Invalido("n", $"'n' debe estar entre 1 y {MaxTop}.");

    private static ValidationException Invalido(string campo, string mensaje) =>
        new([new ValidationFailure(campo, mensaje)]);
}
