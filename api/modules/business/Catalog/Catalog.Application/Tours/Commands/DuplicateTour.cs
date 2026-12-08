using Catalog.Application.Tours.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tours.Commands;

public sealed record DuplicateTourCommand(Guid TourId, string? Name, IReadOnlyList<string> Sections)
    : IRequest<TourResponse>;

public sealed class DuplicateTourCommandValidator : AbstractValidator<DuplicateTourCommand>
{
    public DuplicateTourCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.Name).MaximumLength(2000);
        RuleFor(x => x.Sections).NotEmpty().WithMessage("Indica al menos la sección de datos.");
        RuleFor(x => x.Sections)
            .Must(sections =>
                sections.Any(section =>
                    string.Equals(
                        section,
                        DuplicateTourSections.Details,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            )
            .WithMessage("La sección de datos es obligatoria al duplicar un tour.");
        RuleForEach(x => x.Sections)
            .Must(DuplicateTourSections.IsKnown)
            .WithMessage("Hay una sección desconocida en la solicitud.");
    }
}

public sealed class DuplicateTourCommandHandler(
    IUnitOfWork uow,
    IValidator<DuplicateTourCommand> validator,
    ITourRepository tours,
    TourDuplicator duplicator
) : CommandHandler<DuplicateTourCommand, TourResponse>(uow, validator)
{
    protected override async Task<TourResponse> Execute(
        DuplicateTourCommand request,
        CancellationToken ct
    )
    {
        var source = await tours.FindByIdAsync(request.TourId, ct);
        if (source is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        var sections = request
            .Sections.Select(section => section.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var result = await duplicator.DuplicateAsync(source, request.Name, sections, ct);
        return result.Tour.ToResponse().WithText(result.Name, result.Description);
    }
}
