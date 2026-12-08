using FluentValidation;
using MediatR;
using People.Domain.Entities;
using People.Domain.Enums;
using People.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Application.Suppliers.Dtos;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.Suppliers.Commands;

public sealed record CreateSupplierCommand(
    string Kind,
    string DisplayName,
    Guid CategoryId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
) : IRequest<SupplierResponse>;

public sealed class CreateSupplierCommandValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierCommandValidator()
    {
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

public sealed class CreateSupplierCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateSupplierCommand> validator,
    ISupplierRepository suppliers,
    ISupplierCategoryRepository categories,
    IPersonRepository persons
) : CommandHandler<CreateSupplierCommand, SupplierResponse>(uow, validator)
{
    protected override async Task<SupplierResponse> Execute(
        CreateSupplierCommand request,
        CancellationToken ct
    )
    {
        var category = await categories.FindByIdAsync(request.CategoryId, ct);
        if (category is null)
            throw new NotFoundException($"Categoría con Id '{request.CategoryId}' no encontrada.");

        var person = await ResolvePersonAsync(request, ct);
        var existingRole = await suppliers.FindByPersonIdAsync(person.Id, ct);
        if (existingRole is not null)
            throw new ConflictException("Esta persona ya está registrada como proveedor.");

        var entity = new Supplier(person.Id, request.CategoryId);
        suppliers.Add(entity);
        return entity.ToResponse(person) with
        {
            CategoryName = category.Name,
            CategoryColorHex = category.ColorHex,
        };
    }

    private async Task<Person> ResolvePersonAsync(
        CreateSupplierCommand request,
        CancellationToken ct
    )
    {
        if (request.Kind == "Legal")
        {
            var ruc = new string(request.DocumentNumber!.Where(char.IsDigit).ToArray());
            var legal = await persons.FindLegalByRucAsync(ruc, ct);
            if (legal is null)
            {
                legal = new LegalEntity(request.DisplayName, ruc);
                persons.Add(legal);
            }
            else
                legal.Update(request.DisplayName, ruc);

            PersonContactSync.Apply(legal, request.Phones, request.Emails, request.Addresses);
            return legal;
        }

        var docType = PersonContactSync.ParseNaturalDocument(request.DocumentType);
        var normalized = NaturalPerson.NormalizeDocument(request.DocumentNumber!);
        var natural = await persons.FindNaturalByDocumentAsync(docType, normalized, ct);
        if (natural is null)
        {
            natural = new NaturalPerson(request.DisplayName, docType, request.DocumentNumber!);
            persons.Add(natural);
        }
        else
        {
            natural.UpdateName(request.DisplayName, natural.FirstLastName, natural.SecondLastName);
            natural.ChangeDocument(docType, request.DocumentNumber!);
        }

        PersonContactSync.Apply(natural, request.Phones, request.Emails, request.Addresses);
        return natural;
    }
}
