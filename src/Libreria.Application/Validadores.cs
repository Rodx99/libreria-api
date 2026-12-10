using FluentValidation;

namespace Libreria.Application;

public sealed class GuardarLibroValidator : AbstractValidator<GuardarLibroRequest>
{
    public GuardarLibroValidator()
    {
        RuleFor(x => x.Isbn).NotEmpty().Matches(@"^(\d{9}[\dX]|\d{13})$")
            .WithMessage("El ISBN debe tener 10 o 13 dígitos, sin guiones.");
        RuleFor(x => x.Titulo).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Editorial).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Precio).GreaterThan(0).PrecisionScale(10, 2, true);
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StockMinimo).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CategoriaId).GreaterThan(0);
        RuleFor(x => x.AutorId).GreaterThan(0);
    }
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
