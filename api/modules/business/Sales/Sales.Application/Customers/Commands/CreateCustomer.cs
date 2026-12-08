using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using People.Domain.Repositories;
using Sales.Application.Customers.Dtos;
using Sales.Application.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Customers.Commands;

public sealed record CreateCustomerCommand(
    string Kind,
    string DisplayName,
    Guid LanguageId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
) : IRequest<CustomerResponse>;

public sealed class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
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

public sealed class CreateCustomerCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateCustomerCommand> validator,
    ICustomerRepository customers,
    ILanguageRepository languages,
    IPersonRepository persons
) : CommandHandler<CreateCustomerCommand, CustomerResponse>(uow, validator)
{
    protected override async Task<CustomerResponse> Execute(
        CreateCustomerCommand request,
        CancellationToken ct
    )
    {
        var language = await languages.FindByIdAsync(request.LanguageId, ct);
        if (language is null)
            throw new NotFoundException($"Idioma con Id '{request.LanguageId}' no encontrado.");

        var person = await PersonResolver.ResolveAsync(
            persons,
            request.Kind,
            request.DisplayName,
            request.DocumentType,
            request.DocumentNumber,
            ct
        );
        PersonContactSync.Apply(person, request.Phones, request.Emails, request.Addresses);

        var existing = await customers.FindByPersonIdAsync(person.Id, ct);
        if (existing is not null)
            throw new ConflictException("Esta persona ya está registrada como cliente.");

        var entity = new Customer(person.Id, request.LanguageId);
        customers.Add(entity);
        return entity.ToResponse(person, language.Code, language.Name);
    }
}
