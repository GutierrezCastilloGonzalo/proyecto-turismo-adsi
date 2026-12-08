using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Application.SupplierCategories.Dtos;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierCategories.Commands;

public sealed record CreateSupplierCategoryCommand(string Name, string? ColorHex)
    : IRequest<SupplierCategoryResponse>;

public sealed class CreateSupplierCategoryCommandValidator
    : AbstractValidator<CreateSupplierCategoryCommand>
{
    public CreateSupplierCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ColorHex)
            .Matches("^#[0-9A-Fa-f]{6}$")
            .When(x => !string.IsNullOrWhiteSpace(x.ColorHex))
            .WithMessage("El color debe tener formato #RRGGBB.");
    }
}

public sealed class CreateSupplierCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateSupplierCategoryCommand> validator,
    ISupplierCategoryRepository categories
) : CommandHandler<CreateSupplierCategoryCommand, SupplierCategoryResponse>(uow, validator)
{
    protected override async Task<SupplierCategoryResponse> Execute(
        CreateSupplierCategoryCommand request,
        CancellationToken ct
    )
    {
        var name = request.Name.Trim();
        if (await categories.ExistsByNameAsync(name, ct))
            throw new ConflictException($"Ya existe una categoría con el nombre '{name}'.");

        var entity = new SupplierCategory(name, request.ColorHex);
        categories.Add(entity);
        return entity.ToResponse();
    }
}
