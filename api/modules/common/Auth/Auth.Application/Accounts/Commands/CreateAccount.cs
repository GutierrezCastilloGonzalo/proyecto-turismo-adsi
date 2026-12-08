using Auth.Application.Accounts;
using Auth.Application.Dtos;
using Auth.Application.Services;
using Auth.Application.Validation;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using People.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts.Commands;

public sealed record CreateAccountCommand(
    string Email,
    string Password,
    IReadOnlyList<Guid> RoleIds,
    string FirstName,
    string DocumentType,
    string DocumentNumber,
    string? FirstLastName = null,
    string? SecondLastName = null
) : IRequest<AccountResponse>;

public sealed class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).ApplyPasswordPolicy();
        RuleFor(x => x.RoleIds).NotEmpty().WithMessage("Debes indicar al menos un rol.");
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

public sealed class CreateAccountCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateAccountCommand> validator,
    IAccountRepository accountRepository,
    IRoleRepository roleRepository,
    IPersonRepository persons,
    IPasswordHasher passwordHasher,
    DbContext db,
    IWelcomeEmailSender welcomeEmail,
    IAccountSellerProvisioner sellerProvisioner
) : CommandHandler<CreateAccountCommand, AccountResponse>(uow, validator)
{
    protected override async Task<AccountResponse> Execute(
        CreateAccountCommand request,
        CancellationToken ct
    )
    {
        var existing = await accountRepository.FindByEmailAsync(request.Email, ct);
        if (existing is not null)
            throw new ConflictException($"El correo '{request.Email}' ya se encuentra registrado.");

        var person = await AccountPersonLink.ResolveNaturalAsync(
            persons,
            request.FirstName,
            request.FirstLastName,
            request.SecondLastName,
            request.DocumentType,
            request.DocumentNumber,
            ct
        );

        if (
            !person.ContactEmails.Any(e =>
                e.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase)
            )
        )
        {
            person.AddEmail(
                request.Email,
                People.Domain.Enums.ContactEmailType.Work,
                isPrimary: true
            );
        }

        var linked = await accountRepository.FindActiveByPersonIdAsync(person.Id, ct);
        if (linked is not null)
            throw new ConflictException("Esta persona ya tiene una cuenta.");

        var account = new Account(request.Email, "pending");
        account.SetPasswordHash(passwordHasher.Hash(account, request.Password));
        account.LinkToPerson(person.Id);
        accountRepository.Add(account);

        foreach (var roleId in request.RoleIds.Distinct())
        {
            var role = await roleRepository.GetByIdAsync(roleId, ct);
            if (role is null || !role.IsActive)
                throw new NotFoundException($"Rol con Id '{roleId}' no encontrado.");

            db.Set<AccountRole>().Add(new AccountRole(account.Id, role.Id));
        }

        // Asegurar que el usuario quede registrado como asesor comercial (Seller)
        await sellerProvisioner.EnsureSellerExistsAsync(person.Id, account.Id, ct);

        var response = account.ToResponse(person.DisplayName);

        // Encolar correo de bienvenida en el mismo UoW (transaccional)
        await welcomeEmail.SendWelcomeAsync(account.Email, person.DisplayName, account.Id, ct);

        return response;
    }
}
