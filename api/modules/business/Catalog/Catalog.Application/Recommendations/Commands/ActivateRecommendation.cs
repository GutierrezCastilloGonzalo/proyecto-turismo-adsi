using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Recommendations.Commands;

public sealed record ActivateRecommendationCommand(Guid Id) : IRequest;

public sealed class ActivateRecommendationCommandValidator
    : AbstractValidator<ActivateRecommendationCommand>
{
    public ActivateRecommendationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateRecommendationCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateRecommendationCommand> validator,
    IRecommendationRepository recommendations
) : CommandHandler<ActivateRecommendationCommand>(uow, validator)
{
    protected override async Task Execute(
        ActivateRecommendationCommand request,
        CancellationToken ct
    )
    {
        var entity = await recommendations.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Recomendación con Id '{request.Id}' no encontrada.");

        entity.Activate();
    }
}
