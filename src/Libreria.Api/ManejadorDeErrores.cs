using FluentValidation;
using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Libreria.Api;

/// <summary>Traduce las excepciones de negocio a ProblemDetails; lo demás sigue como 500 sin detalles.</summary>
internal sealed class ManejadorDeErrores(IProblemDetailsService problemas) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception error, CancellationToken ct)
    {
        ProblemDetails? problema = error switch
        {
            ValidationException v => new ValidationProblemDetails(v.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
            { Status = StatusCodes.Status400BadRequest },
            CredencialesInvalidasException or SesionInvalidaException => Crear(StatusCodes.Status401Unauthorized, error),
            NoEncontradoException => Crear(StatusCodes.Status404NotFound, error),
            ConflictoException => Crear(StatusCodes.Status409Conflict, error),
            ReglaNegocioException => Crear(StatusCodes.Status422UnprocessableEntity, error),
            _ => null
        };

        if (problema is null) return false;

        http.Response.StatusCode = problema.Status!.Value;
        return await problemas.TryWriteAsync(new() { HttpContext = http, ProblemDetails = problema });
    }

    private static ProblemDetails Crear(int estado, Exception error) => new() { Status = estado, Detail = error.Message };
}
