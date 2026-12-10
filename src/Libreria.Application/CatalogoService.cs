using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class CatalogoService(
    ICatalogoRepository catalogo,
    IClienteRepository clientes,
    IUnitOfWork uow,
    IValidator<CrearAutorRequest> validadorAutor,
    IValidator<CrearCategoriaRequest> validadorCategoria,
    IValidator<CrearClienteRequest> validadorCliente)
{
    public Task<IReadOnlyList<Autor>> AutoresAsync(CancellationToken ct) => catalogo.AutoresAsync(ct);
    public Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct) => catalogo.CategoriasAsync(ct);
    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct) => clientes.ListarAsync(ct);

    public async Task<Autor> CrearAutorAsync(CrearAutorRequest r, CancellationToken ct)
    {
        await validadorAutor.ValidateAndThrowAsync(r, ct);
        var autor = new Autor(r.Nombre.Trim(), r.Biografia);
        catalogo.Agregar(autor);
        await uow.GuardarCambiosAsync(ct);
        return autor;
    }

    public async Task<Categoria> CrearCategoriaAsync(CrearCategoriaRequest r, CancellationToken ct)
    {
        await validadorCategoria.ValidateAndThrowAsync(r, ct);
        var nombre = r.Nombre.Trim();
        if (await catalogo.ExisteNombreCategoriaAsync(nombre, ct))
            throw new ConflictoException($"Ya existe la categoría '{nombre}'.");

        var categoria = new Categoria(nombre, r.Descripcion);
        catalogo.Agregar(categoria);
        await uow.GuardarCambiosAsync(ct);
        return categoria;
    }

    public async Task<Cliente> CrearClienteAsync(CrearClienteRequest r, CancellationToken ct)
    {
        await validadorCliente.ValidateAndThrowAsync(r, ct);
        var cliente = new Cliente(r.Nombre.Trim(), r.Correo, r.Telefono);
        clientes.Agregar(cliente);
        await uow.GuardarCambiosAsync(ct);
        return cliente;
    }
}
