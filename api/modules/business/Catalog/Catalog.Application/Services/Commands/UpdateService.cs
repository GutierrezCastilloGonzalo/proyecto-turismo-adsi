using Catalog.Application.Services.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Services.Commands;

public sealed record UpdateServiceCommand(Guid Id, string Name, string? ServiceType = null)
    : IRequest<ServiceResponse>;

public sealed class UpdateServiceCommandValidator : AbstractValidator<UpdateServiceCommand>
{
    public UpdateServiceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class UpdateServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateServiceCommand> validator,
    IServiceRepository services,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateServiceCommand, ServiceResponse>(uow, validator)
{
    protected override async Task<ServiceResponse> Execute(
        UpdateServiceCommand request,
        CancellationToken ct
    )
    {
        var entity = await services.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Servicio con Id '{request.Id}' no encontrado.");

        // Sólo cambia el texto, que vive fuera de esta tabla, más el tipo; Touch marca
        // UpdatedAt igual (SetServiceType también lo toca).
        entity.Touch();
        if (request.ServiceType is not null)
            entity.SetServiceType(request.ServiceType);

        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Service,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
