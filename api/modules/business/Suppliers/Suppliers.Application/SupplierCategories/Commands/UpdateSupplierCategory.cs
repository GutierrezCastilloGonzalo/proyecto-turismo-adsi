using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Application.SupplierCategories.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierCategories.Commands;

public sealed record UpdateSupplierCategoryCommand(Guid Id, string Name, string? ColorHex)
    : IRequest<SupplierCategoryResponse>;

public sealed class UpdateSupplierCategoryCommandValidator
    : AbstractValidator<UpdateSupplierCategoryCommand>
{
    public UpdateSupplierCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ColorHex)
            .Matches("^#[0-9A-Fa-f]{6}$")
            .When(x => !string.IsNullOrWhiteSpace(x.ColorHex))
            .WithMessage("El color debe tener formato #RRGGBB.");
    }
}

public sealed class UpdateSupplierCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateSupplierCategoryCommand> validator,
    ISupplierCategoryRepository categories
) : CommandHandler<UpdateSupplierCategoryCommand, SupplierCategoryResponse>(uow, validator)
{
    protected override async Task<SupplierCategoryResponse> Execute(
        UpdateSupplierCategoryCommand request,
        CancellationToken ct
    )
    {
        var entity = await categories.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        var name = request.Name.Trim();
        if (await categories.ExistsByNameExcludingIdAsync(name, request.Id, ct))
            throw new ConflictException($"Ya existe una categoría con el nombre '{name}'.");

        entity.Update(name, request.ColorHex);
        return entity.ToResponse();
    }
}
