using Catalog.Application.Destinations.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Catalog.Application.Destinations.Commands;

public sealed record CreateDestinationCommand(string Name) : IRequest<DestinationResponse>;

public sealed class CreateDestinationCommandValidator : AbstractValidator<CreateDestinationCommand>
{
    public CreateDestinationCommandValidator()
    {
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateDestinationCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateDestinationCommand> validator,
    IDestinationRepository destinations,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateDestinationCommand, DestinationResponse>(uow, validator)
{
    protected override async Task<DestinationResponse> Execute(
        CreateDestinationCommand request,
        CancellationToken ct
    )
    {
        var entity = Domain.Entities.Destination.Create();
        destinations.Add(entity);

        // NameOnly, no NameDescription: el registry declara sólo 'name' para Destination, y
        // UpsertAdminLocaleAsync descarta en silencio cualquier campo no declarado.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Destination,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
