using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using People.Domain.Entities;
using People.Domain.Repositories;
using Sales.Application.Customers.Dtos;
using Sales.Application.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Customers.Commands;

public sealed record UpdateCustomerCommand(
    Guid Id,
    string Kind,
    string DisplayName,
    Guid LanguageId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
) : IRequest<CustomerResponse>;

public sealed class UpdateCustomerCommandValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind)
            .Must(k => k is "Natural" or "Legal")
            .WithMessage("El tipo debe ser Natural o Legal.");
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.LanguageId).NotEmpty();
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

public sealed class UpdateCustomerCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateCustomerCommand> validator,
    ICustomerRepository customers,
    ILanguageRepository languages,
    IPersonRepository persons
) : CommandHandler<UpdateCustomerCommand, CustomerResponse>(uow, validator)
{
    protected override async Task<CustomerResponse> Execute(
        UpdateCustomerCommand request,
        CancellationToken ct
    )
    {
        var entity = await customers.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Cliente con Id '{request.Id}' no encontrado.");

        var language = await languages.FindByIdAsync(request.LanguageId, ct);
        if (language is null)
            throw new NotFoundException($"Idioma con Id '{request.LanguageId}' no encontrado.");

        var person =
            await persons.FindByIdAsync(entity.PersonId, ct)
            ?? throw new NotFoundException("La persona del cliente no existe.");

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

        entity.UpdateLanguage(request.LanguageId);
        return entity.ToResponse(person, language.Code, language.Name);
    }
}
