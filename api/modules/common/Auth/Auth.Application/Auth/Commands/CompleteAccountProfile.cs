using Auth.Application.Accounts;
using Auth.Application.Dtos;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using People.Domain.Entities;
using People.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Auth.Commands;

public sealed record CompleteAccountProfileCommand(
    Guid AccountId,
    string FirstName,
    string DocumentType,
    string DocumentNumber,
    string? FirstLastName = null,
    string? SecondLastName = null
) : IRequest<AccountProfileResponse>;

public sealed class CompleteAccountProfileCommandValidator
    : AbstractValidator<CompleteAccountProfileCommand>
{
    public CompleteAccountProfileCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.FirstLastName).MaximumLength(100);
        RuleFor(x => x.SecondLastName).MaximumLength(100);
        RuleFor(x => x.DocumentType).NotEmpty();
        RuleFor(x => x.DocumentNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DocumentNumber)
            .Must(n => n is { Length: 8 } && n.All(char.IsDigit))
            .When(x => x.DocumentType.Trim().Equals("DNI", StringComparison.OrdinalIgnoreCase))
            .WithMessage("El DNI debe tener 8 dígitos.");
    }
}

public sealed class CompleteAccountProfileCommandHandler(
    IUnitOfWork uow,
    IValidator<CompleteAccountProfileCommand> validator,
    IAccountRepository accounts,
    IPersonRepository persons,
    IUserPermissionRepository userPermissions
) : CommandHandler<CompleteAccountProfileCommand, AccountProfileResponse>(uow, validator)
{
    protected override async Task<AccountProfileResponse> Execute(
        CompleteAccountProfileCommand request,
        CancellationToken ct
    )
    {
        var account =
            await accounts.GetByIdAsync(request.AccountId, ct)
            ?? throw new NotFoundException("Cuenta no encontrada.");

        DomainException.ThrowIf(
            account.IsSystemSeed && account.PersonId is null,
            "La cuenta de sistema no puede crear una ficha civil nueva."
        );

        NaturalPerson person;
        if (account.PersonId is { } existingId)
        {
            person =
                await persons.FindByIdAsync(existingId, ct) as NaturalPerson
                ?? throw new NotFoundException("La ficha de persona de esta cuenta no existe.");

            person.UpdateName(request.FirstName, request.FirstLastName, request.SecondLastName);
            var type = AccountPersonLink.ParseDocument(request.DocumentType);
            var other = await persons.FindNaturalByDocumentAsync(
                type,
                NaturalPerson.NormalizeDocument(request.DocumentNumber),
                ct
            );
            if (other is not null && other.Id != person.Id)
                throw new ConflictException("Ya existe otra persona con ese documento.");

            person.ChangeDocument(type, request.DocumentNumber);
        }
        else
        {
            person = await AccountPersonLink.ResolveNaturalAsync(
                persons,
                request.FirstName,
                request.FirstLastName,
                request.SecondLastName,
                request.DocumentType,
                request.DocumentNumber,
                ct
            );

            var linked = await accounts.FindActiveByPersonIdAsync(person.Id, ct);
            if (linked is not null && linked.Id != account.Id)
                throw new ConflictException("Esta persona ya tiene una cuenta.");

            account.LinkToPerson(person.Id);
        }

        var roles = await userPermissions.GetRoleNamesAsync(account.Id, ct);
        var permissions = await userPermissions.GetPermissionKeysAsync(account.Id, ct);
        return account.ToProfileResponse(
            roles,
            permissions.ToList(),
            AccountPersonLink.ToProfileDto(person)
        );
    }
}
