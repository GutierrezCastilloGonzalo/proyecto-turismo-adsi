using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Entities;
using Pricing.Domain.Enums;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record AddTourAttributeLineCommand(
    Guid TourId,
    Guid VariantAttributeId,
    string CreationMode,
    int SortOrder
) : IRequest<TourAttributeLineResponse>;

public sealed class AddTourAttributeLineCommandValidator
    : AbstractValidator<AddTourAttributeLineCommand>
{
    public AddTourAttributeLineCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.VariantAttributeId).NotEmpty();
        RuleFor(x => x.CreationMode)
            .Must(x => Enum.TryParse<VariantCreationMode>(x, ignoreCase: true, out _))
            .WithMessage(
                $"El modo debe ser uno de: {string.Join(", ", Enum.GetNames<VariantCreationMode>())}."
            );
    }
}

public sealed class AddTourAttributeLineCommandHandler(
    IUnitOfWork uow,
    IValidator<AddTourAttributeLineCommand> validator,
    ITourAttributeLineRepository lines,
    ITourRepository tours,
    IVariantAttributeRepository attributes,
    ISender sender
) : CommandHandler<AddTourAttributeLineCommand, TourAttributeLineResponse>(uow, validator)
{
    protected override async Task<TourAttributeLineResponse> Execute(
        AddTourAttributeLineCommand request,
        CancellationToken ct
    )
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        var attribute = await attributes.FindByIdAsync(request.VariantAttributeId, ct);
        if (attribute is null)
            throw new NotFoundException(
                $"Atributo con Id '{request.VariantAttributeId}' no encontrado."
            );

        var duplicate = await lines.FindByTourAndAttributeAsync(request.TourId, attribute.Id, ct);
        if (duplicate is not null)
            throw new ConflictException($"El tour ya varía por el atributo '{attribute.Code}'.");

        var mode = Enum.Parse<VariantCreationMode>(request.CreationMode, ignoreCase: true);
        var entity = new TourAttributeLine(request.TourId, attribute.Id, mode, request.SortOrder);
        lines.Add(entity);

        var names = await VariantTranslationComposer.LoadAttributeNamesAsync(
            sender,
            [attribute.Id],
            ct
        );
        return entity.ToResponse(attribute.Code, names.NameOrNull(attribute.Id), []);
    }
}
