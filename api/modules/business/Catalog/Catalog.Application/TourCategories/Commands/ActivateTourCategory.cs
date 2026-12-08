using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourCategories.Commands;

public sealed record ActivateTourCategoryCommand(Guid Id) : IRequest;

public sealed class ActivateTourCategoryCommandValidator
    : AbstractValidator<ActivateTourCategoryCommand>
{
    public ActivateTourCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateTourCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateTourCategoryCommand> validator,
    ITourCategoryRepository tourCategories
) : CommandHandler<ActivateTourCategoryCommand>(uow, validator)
{
    protected override async Task Execute(ActivateTourCategoryCommand request, CancellationToken ct)
    {
        var entity = await tourCategories.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        entity.Activate();
    }
}
