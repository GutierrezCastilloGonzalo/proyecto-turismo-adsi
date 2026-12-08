using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierCategories.Commands;

public sealed record DeleteSupplierCategoryCommand(Guid Id) : IRequest;

public sealed class DeleteSupplierCategoryCommandValidator
    : AbstractValidator<DeleteSupplierCategoryCommand>
{
    public DeleteSupplierCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteSupplierCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteSupplierCategoryCommand> validator,
    ISupplierCategoryRepository categories
) : CommandHandler<DeleteSupplierCategoryCommand>(uow, validator)
{
    protected override async Task Execute(
        DeleteSupplierCategoryCommand request,
        CancellationToken ct
    )
    {
        var entity = await categories.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        categories.Remove(entity);
    }
}
