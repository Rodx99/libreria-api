using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class DatosLibroValidator : AbstractValidator<IDatosLibro>
{
    public DatosLibroValidator()
    {
        RuleFor(x => x.Isbn).NotEmpty().Matches(@"^(\d{9}[\dX]|\d{13})$")
            .WithMessage("El ISBN debe tener 10 o 13 dígitos, sin guiones.");
        RuleFor(x => x.Titulo).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Editorial).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Precio).GreaterThan(0).PrecisionScale(10, 2, true);
        RuleFor(x => x.StockMinimo).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CategoriaId).GreaterThan(0);
        RuleFor(x => x.AutorId).GreaterThan(0);
    }
}

public sealed class CrearLibroValidator : AbstractValidator<CrearLibroRequest>
{
    public CrearLibroValidator()
    {
        Include(new DatosLibroValidator());
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
    }
}

public sealed class ActualizarLibroValidator : AbstractValidator<ActualizarLibroRequest>
{
    public ActualizarLibroValidator() => Include(new DatosLibroValidator());
}

public sealed class FiltroLibrosValidator : AbstractValidator<FiltroLibros>
{
    public const int MaxPageSize = 100;

    public FiltroLibrosValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize);
        RuleFor(x => x.Q).MaximumLength(100);
        RuleFor(x => x.Categoria).MaximumLength(80);
    }
}

public sealed class RegistrarVentaValidator : AbstractValidator<RegistrarVentaRequest>
{
    public RegistrarVentaValidator()
    {
        RuleFor(x => x.MetodoPago).IsInEnum();
        RuleFor(x => x.Lineas).NotEmpty().Must(l => l is null || l.Count <= 100)
            .WithMessage("Máximo 100 líneas por venta.");
        RuleForEach(x => x.Lineas).NotNull().ChildRules(linea =>
        {
            linea.RuleFor(l => l.LibroId).GreaterThan(0);
            linea.RuleFor(l => l.Cantidad).InclusiveBetween(1, 1000);
        });
    }
}

public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class CrearAutorValidator : AbstractValidator<CrearAutorRequest>
{
    public CrearAutorValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Biografia).MaximumLength(2000);
    }
}

public sealed class CrearCategoriaValidator : AbstractValidator<CrearCategoriaRequest>
{
    public CrearCategoriaValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Descripcion).MaximumLength(500);
    }
}

public sealed class CrearClienteValidator : AbstractValidator<CrearClienteRequest>
{
    public CrearClienteValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Correo).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrEmpty(x.Correo));
        RuleFor(x => x.Telefono).MaximumLength(30);
    }
}

public static class ReglasPassword
{
    public const int Minimo = 12;
    public const int Maximo = 128;

    public static IRuleBuilderOptions<T, string> PasswordSegura<T>(this IRuleBuilder<T, string> regla) =>
        regla.NotEmpty().Length(Minimo, Maximo);
}

public sealed class RefreshValidator : AbstractValidator<RefreshRequest>
{
    public RefreshValidator() => RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(200);
}

public sealed class CrearUsuarioValidator : AbstractValidator<CrearUsuarioRequest>
{
    public CrearUsuarioValidator()
    {
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Rol).Must(r => r is Roles.Admin or Roles.Vendedor)
            .WithMessage($"El rol debe ser {Roles.Admin} o {Roles.Vendedor}.");
        RuleFor(x => x.Password).PasswordSegura();
    }
}

public sealed class CambiarPasswordValidator : AbstractValidator<CambiarPasswordRequest>
{
    public CambiarPasswordValidator()
    {
        RuleFor(x => x.PasswordActual).NotEmpty().MaximumLength(ReglasPassword.Maximo);
        RuleFor(x => x.PasswordNueva).PasswordSegura().NotEqual(x => x.PasswordActual)
            .WithMessage("La contraseña nueva debe ser distinta de la actual.");
    }
}

public sealed class RestablecerPasswordValidator : AbstractValidator<RestablecerPasswordRequest>
{
    public RestablecerPasswordValidator() => RuleFor(x => x.PasswordNueva).PasswordSegura();
}

public sealed class CrearProveedorValidator : AbstractValidator<CrearProveedorRequest>
{
    public CrearProveedorValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Correo).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrEmpty(x.Correo));
        RuleFor(x => x.Telefono).MaximumLength(30);
    }
}

public sealed class RegistrarCompraValidator : AbstractValidator<RegistrarCompraRequest>
{
    public RegistrarCompraValidator()
    {
        RuleFor(x => x.ProveedorId).GreaterThan(0);
        RuleFor(x => x.Lineas).NotEmpty().Must(l => l is null || l.Count <= 100)
            .WithMessage("Máximo 100 líneas por compra.");
        RuleForEach(x => x.Lineas).NotNull().ChildRules(linea =>
        {
            linea.RuleFor(l => l.LibroId).GreaterThan(0);
            linea.RuleFor(l => l.Cantidad).InclusiveBetween(1, 10_000);
            linea.RuleFor(l => l.CostoUnitario).GreaterThan(0).PrecisionScale(10, 2, true);
        });
    }
}

public sealed class FiltroComprasValidator : AbstractValidator<FiltroCompras>
{
    public FiltroComprasValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, FiltroLibrosValidator.MaxPageSize);
    }
}

public sealed class RegistrarAjusteValidator : AbstractValidator<RegistrarAjusteRequest>
{
    public const int MaxUnidades = 10_000;

    public RegistrarAjusteValidator()
    {
        RuleFor(x => x.LibroId).GreaterThan(0);
        RuleFor(x => x.Cantidad).NotEqual(0).InclusiveBetween(-MaxUnidades, MaxUnidades);
        RuleFor(x => x.Motivo).IsInEnum();
        RuleFor(x => x.Observacion).MaximumLength(300);
        RuleFor(x => x.Observacion).NotEmpty().When(x => x.Motivo == MotivoAjuste.Otro)
            .WithMessage("Con el motivo 'Otro' hay que explicar el ajuste.");
    }
}

public sealed class FiltroAjustesValidator : AbstractValidator<FiltroAjustes>
{
    public FiltroAjustesValidator()
    {
        RuleFor(x => x.LibroId).GreaterThan(0).When(x => x.LibroId is not null);
        RuleFor(x => x.Page).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, FiltroLibrosValidator.MaxPageSize);
    }
}
