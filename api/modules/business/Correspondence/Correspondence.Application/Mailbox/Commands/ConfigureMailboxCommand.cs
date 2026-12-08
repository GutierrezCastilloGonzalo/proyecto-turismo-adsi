using Correspondence.Application.Mailbox.Dtos;
using Correspondence.Domain.Entities;
using Correspondence.Domain.Enums;
using Correspondence.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Correspondence.Application.Mailbox.Commands;

/// <summary>Conecta (o reconecta) el buzón Gmail propio del asesor autenticado.</summary>
public sealed record ConfigureMailboxCommand(
    Guid AccountId,
    string EmailAddress,
    string AppPassword
) : IRequest<MailboxResponse>;

public sealed class ConfigureMailboxCommandValidator : AbstractValidator<ConfigureMailboxCommand>
{
    public ConfigureMailboxCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.EmailAddress).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.AppPassword).NotEmpty().MinimumLength(8).MaximumLength(64);
    }
}

public sealed class ConfigureMailboxCommandHandler(
    IUnitOfWork uow,
    IValidator<ConfigureMailboxCommand> validator,
    IMailboxAccountRepository mailboxes,
    IMailProviderConnectorFactory connectorFactory,
    IMailboxCredentialProtector protector,
    IMailboxWatchSignal watchSignal
) : CommandHandler<ConfigureMailboxCommand, MailboxResponse>(uow, validator)
{
    // Sobrescribe Handle (no Execute) para que la señal salga DESPUÉS del commit de la
    // transacción — si saliera desde Execute, el watcher podría leer el buzón con el
    // estado todavía viejo (ver docs/correspondence.md).
    public override async Task<MailboxResponse> Handle(
        ConfigureMailboxCommand request,
        CancellationToken ct
    )
    {
        var result = await base.Handle(request, ct);
        watchSignal.NotifyMailboxChanged(request.AccountId);
        return result;
    }

    protected override async Task<MailboxResponse> Execute(
        ConfigureMailboxCommand request,
        CancellationToken ct
    )
    {
        // La contraseña de aplicación se valida contra Gmail ANTES de persistir nada:
        // así el usuario recibe un error claro (credenciales inválidas / 2FA no habilitada)
        // en vez de guardar un buzón que nunca va a funcionar.
        var connector = connectorFactory.Resolve(MailProvider.Gmail);
        try
        {
            await connector.TestConnectionAsync(request.EmailAddress, request.AppPassword, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new DomainException(
                "No se pudo conectar con Gmail. Verifica el correo y la contraseña de aplicación (requiere verificación en 2 pasos activa).",
                title: "Credenciales inválidas"
            );
        }

        var encrypted = protector.Protect(request.AppPassword);
        var existing = await mailboxes.GetByAccountIdAsync(request.AccountId, ct);

        MailboxAccount mailbox;
        if (existing is null)
        {
            mailbox = Domain.Entities.MailboxAccount.Connect(
                request.AccountId,
                request.EmailAddress,
                encrypted
            );
            mailboxes.Add(mailbox);
        }
        else
        {
            existing.UpdateCredentials(request.EmailAddress, encrypted);
            mailbox = existing;
        }

        return new MailboxResponse(
            true,
            mailbox.EmailAddress,
            mailbox.Provider.ToString(),
            mailbox.Status.ToString(),
            mailbox.LastSyncedAt,
            mailbox.LastError
        );
    }
}
