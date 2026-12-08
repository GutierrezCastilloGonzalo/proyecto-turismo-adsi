using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierCategories.Commands;

public sealed record ActivateSupplierCategoryCommand(Guid Id) : IRequest;

public sealed class ActivateSupplierCategoryCommandValidator
    : AbstractValidator<ActivateSupplierCategoryCommand>
{
    public ActivateSupplierCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateSupplierCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateSupplierCategoryCommand> validator,
    ISupplierCategoryRepository categories
) : CommandHandler<ActivateSupplierCategoryCommand>(uow, validator)
{
    protected override async Task Execute(
        ActivateSupplierCategoryCommand request,
        CancellationToken ct
    )
    {
        var entity = await categories.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        entity.Activate();
    }
}
