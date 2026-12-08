using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Recommendations.Commands;

public sealed record DeactivateRecommendationCommand(Guid Id) : IRequest;

public sealed class DeactivateRecommendationCommandValidator
    : AbstractValidator<DeactivateRecommendationCommand>
{
    public DeactivateRecommendationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateRecommendationCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateRecommendationCommand> validator,
    IRecommendationRepository recommendations
) : CommandHandler<DeactivateRecommendationCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateRecommendationCommand request,
        CancellationToken ct
    )
    {
        var entity = await recommendations.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Recomendación con Id '{request.Id}' no encontrada.");

        // Archivar no toca las traducciones: conserva su texto para cuando se reactive.
        entity.Deactivate();
    }
}
