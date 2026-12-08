using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourCategories.Commands;

public sealed record DeactivateTourCategoryCommand(Guid Id) : IRequest;

public sealed class DeactivateTourCategoryCommandValidator
    : AbstractValidator<DeactivateTourCategoryCommand>
{
    public DeactivateTourCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateTourCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateTourCategoryCommand> validator,
    ITourCategoryRepository tourCategories
) : CommandHandler<DeactivateTourCategoryCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateTourCategoryCommand request,
        CancellationToken ct
    )
    {
        var entity = await tourCategories.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        // Archivar no toca las traducciones: conserva su texto para cuando se reactive.
        entity.Deactivate();
    }
}
