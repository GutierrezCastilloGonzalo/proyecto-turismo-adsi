using FluentValidation;
using MediatR;
using People.Domain.Repositories;
using Sales.Application.Abstractions;
using Sales.Application.Dtos;
using Sales.Application.Sellers.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Sellers.Commands;

public sealed record CreateSellerCommand(
    string DisplayName,
    string? DocumentType,
    string? DocumentNumber,
    Guid? AccountId,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
) : IRequest<SellerResponse>;

public sealed class CreateSellerCommandValidator : AbstractValidator<CreateSellerCommand>
{
    public CreateSellerCommandValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.DocumentNumber).NotEmpty();
        RuleFor(x => x.DocumentType)
            .Must(t => t is "DNI" or "PASSPORT")
            .WithMessage("El asesor requiere DNI o PASSPORT.");
    }
}

public sealed class CreateSellerCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateSellerCommand> validator,
    ISellerRepository sellers,
    IPersonRepository persons,
    ISellerAccountBinder accountBinder
) : CommandHandler<CreateSellerCommand, SellerResponse>(uow, validator)
{
    protected override async Task<SellerResponse> Execute(
        CreateSellerCommand request,
        CancellationToken ct
    )
    {
        var person = await PersonResolver.ResolveAsync(
            persons,
            "Natural",
            request.DisplayName,
            request.DocumentType,
            request.DocumentNumber,
            ct,
            naturalOnly: true
        );
        PersonContactSync.Apply(person, request.Phones, request.Emails, request.Addresses);

        var existing = await sellers.FindByPersonIdAsync(person.Id, ct);
        if (existing is not null)
            throw new ConflictException("Esta persona ya está registrada como asesor.");

        if (request.AccountId is { } accountId)
        {
            var taken = await sellers.FindByAccountIdAsync(accountId, ct);
            if (taken is not null)
                throw new ConflictException("Esa cuenta ya está vinculada a otro asesor.");
            await accountBinder.BindAsync(accountId, person.Id, ct);
        }

        var entity = new Seller(person.Id, request.AccountId);
        sellers.Add(entity);
        return entity.ToResponse(person);
    }
}
