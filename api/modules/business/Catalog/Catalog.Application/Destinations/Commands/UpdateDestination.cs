using Catalog.Application.Destinations.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Destinations.Commands;

public sealed record UpdateDestinationCommand(Guid Id, string Name) : IRequest<DestinationResponse>;

public sealed class UpdateDestinationCommandValidator : AbstractValidator<UpdateDestinationCommand>
{
    public UpdateDestinationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class UpdateDestinationCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateDestinationCommand> validator,
    IDestinationRepository destinations,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateDestinationCommand, DestinationResponse>(uow, validator)
{
    protected override async Task<DestinationResponse> Execute(
        UpdateDestinationCommand request,
        CancellationToken ct
    )
    {
        var entity = await destinations.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Destino con Id '{request.Id}' no encontrado.");

        // Sólo cambia el texto, que vive fuera de esta tabla; Touch marca UpdatedAt igual.
        entity.Touch();

        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Destination,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
