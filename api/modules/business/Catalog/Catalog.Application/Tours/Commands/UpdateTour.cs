using Catalog.Application.Tours.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tours.Commands;

public sealed record UpdateTourCommand(
    Guid Id,
    string Name,
    string? Description,
    int Days,
    int Nights
) : IRequest<TourResponse>;

public sealed class UpdateTourCommandValidator : AbstractValidator<UpdateTourCommand>
{
    public UpdateTourCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Days).GreaterThan(0).WithMessage("Los días deben ser mayores a cero.");
        RuleFor(x => x.Nights)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Las noches no pueden ser negativas.");
    }
}

public sealed class UpdateTourCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateTourCommand> validator,
    ITourRepository tours,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateTourCommand, TourResponse>(uow, validator)
{
    protected override async Task<TourResponse> Execute(
        UpdateTourCommand request,
        CancellationToken ct
    )
    {
        var entity = await tours.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tour con Id '{request.Id}' no encontrado.");

        entity.Update(request.Days, request.Nights);

        // Description vacía borra la fila existente: es el contrato declarado del sync.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tour,
            entity.Id,
            TranslationFieldValues.NameDescription(request.Name, request.Description),
            ct
        );

        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();

        return entity.ToResponse().WithText(request.Name.Trim(), description);
    }
}
