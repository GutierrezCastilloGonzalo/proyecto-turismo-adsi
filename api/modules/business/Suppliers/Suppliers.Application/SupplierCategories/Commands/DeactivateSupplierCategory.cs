using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierCategories.Commands;

public sealed record DeactivateSupplierCategoryCommand(Guid Id) : IRequest;

public sealed class DeactivateSupplierCategoryCommandValidator
    : AbstractValidator<DeactivateSupplierCategoryCommand>
{
    public DeactivateSupplierCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateSupplierCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateSupplierCategoryCommand> validator,
    ISupplierCategoryRepository categories
) : CommandHandler<DeactivateSupplierCategoryCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateSupplierCategoryCommand request,
        CancellationToken ct
    )
    {
        var entity = await categories.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        entity.Deactivate();
    }
}
