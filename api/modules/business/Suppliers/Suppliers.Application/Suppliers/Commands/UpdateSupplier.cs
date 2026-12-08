using FluentValidation;
using MediatR;
using People.Domain.Entities;
using People.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Application.Suppliers.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.Suppliers.Commands;

public sealed record UpdateSupplierCommand(
    Guid Id,
    string Kind,
    string DisplayName,
    Guid CategoryId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
) : IRequest<SupplierResponse>;

public sealed class UpdateSupplierCommandValidator : AbstractValidator<UpdateSupplierCommand>
{
    public UpdateSupplierCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind)
            .Must(k => k is "Natural" or "Legal")
            .WithMessage("El tipo debe ser Natural o Legal.");
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.DocumentNumber).NotEmpty();
        RuleFor(x => x.DocumentType)
            .Must(t => t is "DNI" or "PASSPORT")
            .When(x => x.Kind == "Natural")
            .WithMessage("Persona natural requiere DNI o PASSPORT.");
        RuleFor(x => x.DocumentNumber)
            .Must(n => n is { Length: 11 } && n.All(char.IsDigit))
            .When(x => x.Kind == "Legal")
            .WithMessage("El RUC debe tener 11 dígitos.");
    }
}

public sealed class UpdateSupplierCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateSupplierCommand> validator,
    ISupplierRepository suppliers,
    ISupplierCategoryRepository categories,
    IPersonRepository persons
) : CommandHandler<UpdateSupplierCommand, SupplierResponse>(uow, validator)
{
    protected override async Task<SupplierResponse> Execute(
        UpdateSupplierCommand request,
        CancellationToken ct
    )
    {
        var entity = await suppliers.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Proveedor con Id '{request.Id}' no encontrado.");

        var category = await categories.FindByIdAsync(request.CategoryId, ct);
        if (category is null)
            throw new NotFoundException($"Categoría con Id '{request.CategoryId}' no encontrada.");

        var person =
            await persons.FindByIdAsync(entity.PersonId, ct)
            ?? throw new NotFoundException("La persona del proveedor no existe.");

        switch (person)
        {
            case NaturalPerson natural:
                DomainException.ThrowIf(
                    request.Kind != "Natural",
                    "El tipo de persona no coincide con el registro existente."
                );
                natural.UpdateName(
                    request.DisplayName,
                    natural.FirstLastName,
                    natural.SecondLastName
                );
                if (!string.IsNullOrWhiteSpace(request.DocumentNumber))
                    natural.ChangeDocument(
                        PersonContactSync.ParseNaturalDocument(request.DocumentType),
                        request.DocumentNumber
                    );
                PersonContactSync.Apply(natural, request.Phones, request.Emails, request.Addresses);
                break;
            case LegalEntity legal:
                DomainException.ThrowIf(
                    request.Kind != "Legal",
                    "El tipo de persona no coincide con el registro existente."
                );
                legal.Update(request.DisplayName, request.DocumentNumber ?? legal.Ruc);
                PersonContactSync.Apply(legal, request.Phones, request.Emails, request.Addresses);
                break;
        }

        entity.UpdateCategory(request.CategoryId);
        return entity.ToResponse() with
        {
            CategoryName = category.Name,
            CategoryColorHex = category.ColorHex,
        };
    }
}
