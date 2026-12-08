using FluentValidation;
using MediatR;
using Purchases.Application.SupplierPayments.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Storage.Abstractions;

namespace Purchases.Application.SupplierPayments.Commands;

/// <summary>
/// Sube el voucher del pago y lo deja adjunto; si ya había uno, lo reemplaza. Va en un paso aparte
/// del registro porque el archivo se guarda bajo el id del pago (mismo criterio que los abonos de
/// Billing). No toma el lock de la orden (contrato de locks en <c>IPurchaseOrderRepository</c>):
/// no cambia saldo ni estado, y la subida al bucket lo retendría mientras dura. Por eso, si una
/// anulación confirma mientras se sube el archivo, el voucher queda adjunto a un pago anulado: es
/// inocuo (no mueve saldo) y es el mismo comportamiento que Billing.
/// </summary>
public sealed record AttachSupplierPaymentReceiptCommand(Guid PaymentId, StorageFileDto File)
    : IRequest<SupplierPaymentResponse>;

public sealed class AttachSupplierPaymentReceiptValidator
    : AbstractValidator<AttachSupplierPaymentReceiptCommand>
{
    public AttachSupplierPaymentReceiptValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty().WithMessage("El pago es obligatorio.");
        RuleFor(x => x.File).NotNull().WithMessage("El archivo es obligatorio.");
        RuleFor(x => x.File.Buffer)
            .NotEmpty()
            .WithMessage("El archivo está vacío.")
            .When(x => x.File is not null);
    }
}

public sealed class AttachSupplierPaymentReceiptHandler(
    IUnitOfWork uow,
    IValidator<AttachSupplierPaymentReceiptCommand> validator,
    ISupplierPaymentRepository payments,
    IStorageService storage
) : CommandHandler<AttachSupplierPaymentReceiptCommand, SupplierPaymentResponse>(uow, validator)
{
    protected override async Task<SupplierPaymentResponse> Execute(
        AttachSupplierPaymentReceiptCommand request,
        CancellationToken ct
    )
    {
        var payment =
            await payments.FindByIdAsync(request.PaymentId, ct)
            ?? throw new NotFoundException(
                $"Pago a proveedor con Id '{request.PaymentId}' no encontrado."
            );

        // Antes de subir: rechazarlo después dejaría el archivo huérfano en el bucket.
        payment.EnsureCanAttachReceipt();

        // El tamaño y el MIME los valida el storage contra el [FileConfig] de
        // SupplierPayment.Receipt: el catálogo que consume el admin y lo que acepta la API no se
        // pueden separar. Se sube antes de commitear porque el bucket y Postgres no son atómicos:
        // al revés quedaría una fila apuntando a un archivo inexistente, peor que un huérfano.
        var stored = await storage.ReplaceForEntityAsync(
            payment,
            nameof(SupplierPayment.Receipt),
            request.File,
            payment.Receipt,
            ct
        );

        payment.AttachReceipt(stored);
        return payment.ToResponse();
    }
}
