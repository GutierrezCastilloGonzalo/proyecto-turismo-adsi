using Catalog.Application.Tours.Dtos;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Catalog.Application.Tours.Commands;

public sealed record CreateTourCommand(string Name, string? Description, int Days, int Nights)
    : IRequest<TourResponse>;

public sealed class CreateTourCommandValidator : AbstractValidator<CreateTourCommand>
{
    public CreateTourCommandValidator()
    {
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Days).GreaterThan(0).WithMessage("Los días deben ser mayores a cero.");
        RuleFor(x => x.Nights)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Las noches no pueden ser negativas.");
    }
}

public sealed class CreateTourCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateTourCommand> validator,
    ITourRepository tours,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateTourCommand, TourResponse>(uow, validator)
{
    protected override async Task<TourResponse> Execute(
        CreateTourCommand request,
        CancellationToken ct
    )
    {
        var entity = new Tour(request.Days, request.Nights);
        tours.Add(entity);

        // El Id ya existe (BaseEntity lo inicializa con Guid.NewGuid()), así que no hace falta
        // flush intermedio. El sync escribe sobre el mismo DbContext scoped: el tour y sus filas
        // 'es' commitean juntos en la transacción que abre CommandHandler.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tour,
            entity.Id,
            TranslationFieldValues.NameDescription(request.Name, request.Description),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim(), request.Description?.Trim());
    }
}
