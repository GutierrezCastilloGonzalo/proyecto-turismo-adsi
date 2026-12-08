using Billing.Application.Dtos;
using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Storage.Abstractions;

namespace Billing.Application.Payments.Commands;

/// <summary>
/// Sube el voucher del abono y lo deja adjunto. Va en un paso aparte del registro porque el
/// archivo se guarda bajo el id del movimiento, y ese id no existe hasta tenerlo creado.
/// </summary>
public sealed record AttachPaymentReceiptCommand(Guid PaymentId, StorageFileDto File)
    : IRequest<PaymentResponse>;

public sealed class AttachPaymentReceiptCommandValidator
    : AbstractValidator<AttachPaymentReceiptCommand>
{
    public AttachPaymentReceiptCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.File).NotNull();
        RuleFor(x => x.File.Buffer)
            .NotEmpty()
            .WithMessage("El archivo está vacío.")
            .When(x => x.File is not null);
    }
}

public sealed class AttachPaymentReceiptCommandHandler(
    IUnitOfWork uow,
    IValidator<AttachPaymentReceiptCommand> validator,
    IPaymentRepository payments,
    IStorageService storage
) : CommandHandler<AttachPaymentReceiptCommand, PaymentResponse>(uow, validator)
{
    protected override async Task<PaymentResponse> Execute(
        AttachPaymentReceiptCommand request,
        CancellationToken ct
    )
    {
        var entity =
            await payments.FindByIdAsync(request.PaymentId, ct)
            ?? throw new NotFoundException($"Abono con Id '{request.PaymentId}' no encontrado.");

        // El tamaño y el MIME los valida el propio storage contra el [FileConfig] de
        // Payment.Receipt, así que el catálogo que consume el admin y lo que acepta la API no se
        // pueden separar.
        //
        // Reemplaza, no acumula: si ya había voucher, el anterior sale del bucket. Se sube antes de
        // commitear porque el bucket y Postgres no son atómicos, y al revés quedaría una fila
        // apuntando a un archivo inexistente, que es peor que un huérfano.
        // ReplaceForEntityAsync no tiene sobrecarga por expresión, así que va por nombre; nameof
        // mantiene el vínculo con la propiedad si alguien la renombra.
        var stored = await storage.ReplaceForEntityAsync(
            entity,
            nameof(Payment.Receipt),
            request.File,
            entity.Receipt,
            ct
        );

        entity.AttachReceipt(stored);
        return entity.ToResponse();
    }
}
