using FluentValidation;
using MediatR;
using People.Domain.Entities;
using People.Domain.Repositories;
using Sales.Application.Abstractions;
using Sales.Application.Dtos;
using Sales.Application.Sellers.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Sellers.Commands;

public sealed record UpdateSellerCommand(
    Guid Id,
    string DisplayName,
    string? DocumentType,
    string? DocumentNumber,
    Guid? AccountId,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
) : IRequest<SellerResponse>;

public sealed class UpdateSellerCommandValidator : AbstractValidator<UpdateSellerCommand>
{
    public UpdateSellerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.DocumentNumber).NotEmpty();
        RuleFor(x => x.DocumentType)
            .Must(t => t is "DNI" or "PASSPORT")
            .WithMessage("El asesor requiere DNI o PASSPORT.");
    }
}

public sealed class UpdateSellerCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateSellerCommand> validator,
    ISellerRepository sellers,
    IPersonRepository persons,
    ISellerAccountBinder accountBinder
) : CommandHandler<UpdateSellerCommand, SellerResponse>(uow, validator)
{
    protected override async Task<SellerResponse> Execute(
        UpdateSellerCommand request,
        CancellationToken ct
    )
    {
        var entity = await sellers.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Asesor con Id '{request.Id}' no encontrado.");

        var person =
            await persons.FindByIdAsync(entity.PersonId, ct) as NaturalPerson
            ?? throw new NotFoundException("La persona del asesor no existe o no es natural.");

        person.UpdateName(request.DisplayName, person.FirstLastName, person.SecondLastName);
        if (!string.IsNullOrWhiteSpace(request.DocumentNumber))
            person.ChangeDocument(
                PersonContactSync.ParseNaturalDocument(request.DocumentType),
                request.DocumentNumber
            );
        PersonContactSync.Apply(person, request.Phones, request.Emails, request.Addresses);

        if (entity.AccountId != request.AccountId)
        {
            if (entity.AccountId is { } previous)
                await accountBinder.UnbindIfMatchesAsync(previous, person.Id, ct);

            if (request.AccountId is { } next)
            {
                var taken = await sellers.FindByAccountIdAsync(next, ct);
                if (taken is not null && taken.Id != entity.Id)
                    throw new ConflictException("Esa cuenta ya está vinculada a otro asesor.");
                await accountBinder.BindAsync(next, person.Id, ct);
            }

            entity.SetAccount(request.AccountId);
        }

        return entity.ToResponse(person);
    }
}
