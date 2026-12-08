using Catalog.Application.Services.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Catalog.Application.Services.Commands;

public sealed record CreateServiceCommand(string Name, string? ServiceType = null)
    : IRequest<ServiceResponse>;

public sealed class CreateServiceCommandValidator : AbstractValidator<CreateServiceCommand>
{
    public CreateServiceCommandValidator()
    {
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateServiceCommand> validator,
    IServiceRepository services,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateServiceCommand, ServiceResponse>(uow, validator)
{
    protected override async Task<ServiceResponse> Execute(
        CreateServiceCommand request,
        CancellationToken ct
    )
    {
        var entity = Domain.Entities.Service.Create();
        if (request.ServiceType is not null)
            entity.SetServiceType(request.ServiceType);
        services.Add(entity);

        // NameOnly, no NameDescription: el registry declara sólo 'name' para Service, y
        // UpsertAdminLocaleAsync descarta en silencio cualquier campo no declarado.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Service,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
