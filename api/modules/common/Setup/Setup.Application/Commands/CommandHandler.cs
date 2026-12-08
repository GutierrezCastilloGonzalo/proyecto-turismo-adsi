using FluentValidation;
using MediatR;
using Setup.Application.Common;

namespace Setup.Application.Commands;

/// <summary>
/// Base de command handlers con transacción automática.
///
/// Flujo Handle: BeginTx → Execute → SaveChanges → CommitTx (todo o nada).
/// - Controller / MediatR → Send → Handle.
/// - Composición interna → ExecuteValidated (sin flush) o ExecuteValidatedAndSave (con flush intermedio).
/// - Nunca usar ISender.Send dentro de un handler de escritura.
/// </summary>
public abstract class CommandHandler<TCommand, TResult>(
    IUnitOfWork uow,
    IValidator<TCommand> validator
) : IRequestHandler<TCommand, TResult>
    where TCommand : IRequest<TResult>
{
    protected IUnitOfWork Uow { get; } = uow;
    protected IValidator<TCommand> Validator { get; } = validator;

    /// <summary>Lógica de negocio. No valida ni llama SaveChanges.</summary>
    protected abstract Task<TResult> Execute(TCommand request, CancellationToken ct);

    /// <summary>Composición sin flush intermedio.</summary>
    public async Task<TResult> ExecuteValidated(TCommand request, CancellationToken ct)
    {
        await Validator.ValidateAndThrowAsync(request, ct);
        return await Execute(request, ct);
    }

    /// <summary>Composición con flush. Visible dentro de la tx del Handle outer; no es commit final.</summary>
    public async Task<TResult> ExecuteValidatedAndSave(TCommand request, CancellationToken ct)
    {
        await Validator.ValidateAndThrowAsync(request, ct);
        var result = await Execute(request, ct);
        await Uow.SaveChangesAsync(ct);
        return result;
    }

    public virtual async Task<TResult> Handle(TCommand request, CancellationToken ct)
    {
        var ownsTransaction = !Uow.IsInTransaction;
        if (ownsTransaction)
            await Uow.BeginTransactionAsync(ct);

        try
        {
            var result = await Execute(request, ct);
            await Uow.SaveChangesAsync(ct);
            if (ownsTransaction)
                await Uow.CommitTransactionAsync(ct);
            return result;
        }
        catch
        {
            if (ownsTransaction && Uow.IsInTransaction)
                await Uow.RollbackTransactionAsync(ct);
            throw;
        }
    }
}

/// <summary>Comandos void. Misma semántica que <see cref="CommandHandler{TCommand,TResult}"/>.</summary>
public abstract class CommandHandler<TCommand>(IUnitOfWork uow, IValidator<TCommand> validator)
    : IRequestHandler<TCommand>
    where TCommand : IRequest
{
    protected IUnitOfWork Uow { get; } = uow;
    protected IValidator<TCommand> Validator { get; } = validator;

    protected abstract Task Execute(TCommand request, CancellationToken ct);

    public async Task ExecuteValidated(TCommand request, CancellationToken ct)
    {
        await Validator.ValidateAndThrowAsync(request, ct);
        await Execute(request, ct);
    }

    public async Task ExecuteValidatedAndSave(TCommand request, CancellationToken ct)
    {
        await Validator.ValidateAndThrowAsync(request, ct);
        await Execute(request, ct);
        await Uow.SaveChangesAsync(ct);
    }

    public virtual async Task Handle(TCommand request, CancellationToken ct)
    {
        var ownsTransaction = !Uow.IsInTransaction;
        if (ownsTransaction)
            await Uow.BeginTransactionAsync(ct);

        try
        {
            await Execute(request, ct);
            await Uow.SaveChangesAsync(ct);
            if (ownsTransaction)
                await Uow.CommitTransactionAsync(ct);
        }
        catch
        {
            if (ownsTransaction && Uow.IsInTransaction)
                await Uow.RollbackTransactionAsync(ct);
            throw;
        }
    }
}
